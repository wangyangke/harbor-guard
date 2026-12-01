using UnityEngine;
namespace HarborGuard
{
    public sealed class OwnedMaterial : MonoBehaviour
    {
        public Material Material;
        private void OnDestroy() { if(Material!=null)Destroy(Material); }
    }
}
