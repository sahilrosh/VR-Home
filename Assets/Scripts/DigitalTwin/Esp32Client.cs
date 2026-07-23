using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace VRCooked.DigitalTwin
{
    /// <summary>
    /// HTTP client for the MicroPython ESP32 web server (pyesp32/main.py).
    /// Connect your PC or VR headset to the ESP32 access point first.
    /// </summary>
    public class Esp32Client : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("ESP32 AP IP address. Default MicroPython AP address is 192.168.4.1")]
        string m_BaseUrl = "http://192.168.4.1";

        [SerializeField]
        [Tooltip("How often to poll GET /status (seconds). Set to 0 to disable polling.")]
        float m_PollInterval = 0.5f;

        [SerializeField]
        bool m_LogRequests;

        Esp32DeviceStatus m_LastStatus;
        bool m_IsConnected;
        Coroutine m_PollRoutine;

        public Esp32DeviceStatus LastStatus => m_LastStatus;
        public bool IsConnected => m_IsConnected;

        public event Action<Esp32DeviceStatus> OnStatusUpdated;
        public event Action<bool> OnConnectionChanged;

        public string BaseUrl
        {
            get => m_BaseUrl;
            set => m_BaseUrl = value.TrimEnd('/');
        }

        void OnEnable()
        {
            if (m_PollInterval > 0f)
                m_PollRoutine = StartCoroutine(PollStatusLoop());
        }

        void OnDisable()
        {
            if (m_PollRoutine != null)
            {
                StopCoroutine(m_PollRoutine);
                m_PollRoutine = null;
            }
        }

        IEnumerator PollStatusLoop()
        {
            var wait = new WaitForSeconds(m_PollInterval);
            while (true)
            {
                yield return FetchStatus();
                yield return wait;
            }
        }

        public void RefreshStatus()
        {
            StartCoroutine(FetchStatus());
        }

        public IEnumerator FetchStatus()
        {
            using var request = UnityWebRequest.Get($"{m_BaseUrl}/status");
            request.timeout = 3;
            yield return request.SendWebRequest();

            var success = request.result == UnityWebRequest.Result.Success;
            SetConnected(success);

            if (!success)
            {
                if (m_LogRequests)
                    Debug.LogWarning($"[Esp32Client] Status request failed: {request.error}");
                yield break;
            }

            try
            {
                var status = JsonUtility.FromJson<Esp32DeviceStatus>(request.downloadHandler.text);
                m_LastStatus = status;
                OnStatusUpdated?.Invoke(status);

                if (m_LogRequests)
                    Debug.Log($"[Esp32Client] Status: {request.downloadHandler.text}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Esp32Client] Failed to parse status JSON: {ex.Message}");
            }
        }

        public void ToggleDevice(Esp32DeviceId deviceId, bool isOn)
        {
            StartCoroutine(SendToggle(deviceId, isOn));
        }

        public IEnumerator SendToggle(Esp32DeviceId deviceId, bool isOn)
        {
            var state = isOn ? "1" : "0";
            var url = $"{m_BaseUrl}/toggle?device={deviceId.ToApiName()}&state={state}";

            using var request = UnityWebRequest.Get(url);
            request.timeout = 3;
            yield return request.SendWebRequest();

            var success = request.result == UnityWebRequest.Result.Success;
            SetConnected(success);

            if (!success)
            {
                Debug.LogWarning($"[Esp32Client] Toggle failed for {deviceId}: {request.error}");
                yield break;
            }

            if (m_LogRequests)
                Debug.Log($"[Esp32Client] Toggled {deviceId} -> {(isOn ? "ON" : "OFF")}");

            yield return FetchStatus();
        }

        void SetConnected(bool connected)
        {
            if (m_IsConnected == connected)
                return;

            m_IsConnected = connected;
            OnConnectionChanged?.Invoke(connected);

            if (m_LogRequests)
                Debug.Log(connected ? "[Esp32Client] Connected to ESP32" : "[Esp32Client] Lost ESP32 connection");
        }
    }
}
