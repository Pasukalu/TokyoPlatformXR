using UnityEngine;
namespace Koenji {
[PreferBinarySerialization]
public class GroveTiles : ScriptableObject {
    public Mesh[] sections, distant;
    public string[] parents;
    public Material canopy;
}
}
