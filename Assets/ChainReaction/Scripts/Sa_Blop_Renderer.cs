
using System.Collections.Generic;
using UnityEngine;

namespace Athena.ChainReaction
{
    public class Sa_Blop_Renderer : MonoBehaviour
    {
        public List<GameObject> _Renderer2;
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        public void setMat(Material material)
        {
            foreach (GameObject go in _Renderer2)
            {
                if (go != null)
                {
                    go.GetComponent<Renderer>().material = material;

                }
            }
        }
    }
}
