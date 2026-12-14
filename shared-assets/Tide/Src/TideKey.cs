using UnityEngine;
using UdonSharp;
namespace TokyoPlatform.Udon {
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TideKey : UdonSharpBehaviour {
    public TidePost post;
    public int side;
    public override void Interact() { post.Press(side); }
}
}
