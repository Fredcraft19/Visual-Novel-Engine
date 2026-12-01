using System.Collections;
using UnityEngine;

namespace Interpretation
{
    public class InterpreterComponent : MonoBehaviour
    {
        [Tooltip("Include the file extension")]
        public string mainFileName = "example.vns";

        void Start()
        {
            StartCoroutine(wait());
        }

        IEnumerator wait()
        {
            yield return new WaitForSeconds(1.5f);
            VN.Interpret(mainFileName);
        }
    }
}