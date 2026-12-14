using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Koenji
{
    // Two complete generations. Never open the current slot for writing. Previous Unity
    // preferences are read-only migration input, including when launching a V5.4 rollback.
    public sealed class JourneyStore
    {
        [Serializable] class Field { public string key; public int number; public float scalar; }
        [Serializable] class Journey { public int version = 6; public long revision; public List<Field> values = new List<Field>(); }
        [Serializable] class Packet { public string payload, digest; }
        readonly string root;
        readonly bool legacy;
        Journey data = new Journey();
        string current;
        bool blocked;
        public bool Recovered { get; private set; }
        public long Revision => data.revision;
        public bool Isolated => !legacy;
        public JourneyStore(string directory, bool migrate)
        {
            root = directory;
            legacy = migrate;
            foreach (string slot in new[]{"a","b"})
            {
                string path = Path.Combine(root, slot+".json");
                if (!File.Exists(path)) continue;
                try
                {
                    var candidate = Verify(path);
                    if (candidate.version > 6) { blocked = true; continue; }
                    if (candidate.version != 6 || candidate.revision < 1 || candidate.values == null || candidate.values.Count == 0)
                        throw new InvalidDataException();
                    if (candidate.revision > Revision) { current = path; data = candidate; }
                }
                catch(Exception e) { Recovered = true; Debug.LogWarning("V55SAVE invalid "+slot+" "+e.GetType().Name); }
            }
            if (legacy && PlayerPrefs.GetInt("Koenji.XR.3.saveVer",0)>6) blocked=true;
            Debug.Log("V55LOAD rev="+Revision+" isolated="+Isolated+" recovery="+Recovered+" blocked="+blocked);
        }
        static string Digest(string json)
        {
            using (var hash=SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(json)));
        }
        static Journey Verify(string path)
        {
            var packet=JsonUtility.FromJson<Packet>(File.ReadAllText(path));
            if (packet==null || string.IsNullOrEmpty(packet.payload) || Digest(packet.payload)!=packet.digest)
                throw new InvalidDataException("Journey checksum");
            return JsonUtility.FromJson<Journey>(packet.payload);
        }
        Field Find(string key, bool create=false)
        {
            foreach(var value in data.values) if (value.key==key) return value;
            if(!create) return null;
            var item=new Field{key=key}; data.values.Add(item); return item;
        }
        bool Migrate => legacy && current==null;
        public bool HasKey(string k) => Find(k)!=null || (Migrate && PlayerPrefs.HasKey(k));
        public int GetInt(string k,int fallback=0) => Find(k)?.number ?? (Migrate?PlayerPrefs.GetInt(k,fallback):fallback);
        public float GetFloat(string k,float fallback=0) => Find(k)?.scalar ?? (Migrate?PlayerPrefs.GetFloat(k,fallback):fallback);
        public void SetInt(string k,int value) => Find(k,true).number=value;
        public void SetFloat(string k,float value) => Find(k,true).scalar=value;
        public bool Commit()
        {
            if (blocked) return false;
            var previous=Revision;
            try
            {
                Directory.CreateDirectory(root);
                string a=Path.Combine(root,"a.json");
                string next=current==a?Path.Combine(root,"b.json"):a;
                string staging=next+".tmp";
                data.revision++;
                string json=JsonUtility.ToJson(data);
                byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Packet{payload=json,digest=Digest(json)}));
                using(var f=new FileStream(staging,FileMode.Create,FileAccess.Write,FileShare.None))
                { f.Write(bytes,0,bytes.Length); f.Flush(true); }
                if (Verify(staging).revision!=Revision) throw new InvalidDataException("Journey revision");
                // Android shared storage need not support File.Replace. Only remove the
                // inactive generation, then publish with a same-directory rename.
                if (File.Exists(next)) File.Delete(next);
                File.Move(staging,next);
                current=next;
                return true;
            }
            catch(Exception error)
            {
                data.revision=previous;
                Debug.LogError("V55SAVE write failed "+error.GetType().Name+" keep="+Revision);
                return false;
            }
        }
    }
}
