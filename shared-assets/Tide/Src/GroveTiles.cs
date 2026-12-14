using UnityEngine;
namespace Koenji {
[PreferBinarySerialization]
public class GroveTiles : ScriptableObject {
    public Mesh[] sections;
    public string[] parents;
    public Material canopy;
}
}
