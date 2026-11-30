using TMPro;
using UnityEngine;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Shows the build version from Player Settings, so the label never drifts out of date.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class FurnaceVersionLabel : MonoBehaviour
    {
        [SerializeField] private string format = "BUILD {0}  ·  PROTOTYPE";

        private void Start()
        {
            GetComponent<TMP_Text>().text = string.Format(format, Application.version);
        }
    }
}
