using UnityEngine;

namespace VRCooked.DigitalTwin
{
    /// <summary>
    /// Simple on-screen debug panel for testing without VR hardware.
    /// </summary>
    public class DigitalTwinDebugUI : MonoBehaviour
    {
        [SerializeField]
        bool m_ShowDebugPanel;

        [SerializeField]
        DigitalTwinManager m_Manager;

        [SerializeField]
        Esp32Client m_Client;

        void Awake()
        {
            if (m_Manager == null)
                m_Manager = FindObjectOfType<DigitalTwinManager>();

            if (m_Client == null)
                m_Client = FindObjectOfType<Esp32Client>();
        }

        void OnGUI()
        {
            if (!m_ShowDebugPanel || m_Manager == null || m_Client == null)
                return;

            const int width = 220;
            const int height = 28;
            var x = 10;
            var y = 10;

            GUI.Box(new Rect(x - 5, y - 5, width + 10, height * 7 + 20), "Digital Twin");

            y += 20;
            GUI.Label(new Rect(x, y, width, height), m_Client.IsConnected ? "ESP32: Connected" : "ESP32: Offline");
            y += height;

            DrawToggleButton(ref y, x, width, height, Esp32DeviceId.Hall, "Hall Light");
            DrawToggleButton(ref y, x, width, height, Esp32DeviceId.Bed1, "Bedroom 1");
            DrawToggleButton(ref y, x, width, height, Esp32DeviceId.Bed2, "Bedroom 2");
            DrawToggleButton(ref y, x, width, height, Esp32DeviceId.Fan1, "Fan 1");
            DrawToggleButton(ref y, x, width, height, Esp32DeviceId.Fan2, "Fan 2");
        }

        void DrawToggleButton(ref int y, int x, int width, int height, Esp32DeviceId deviceId, string label)
        {
            if (GUI.Button(new Rect(x, y, width, height), label))
                m_Manager.ToggleDevice(deviceId);

            y += height + 4;
        }
    }
}
