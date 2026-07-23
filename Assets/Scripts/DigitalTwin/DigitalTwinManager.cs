using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VRCooked.DigitalTwin
{
    /// <summary>
    /// Keeps the Unity house in sync with the physical ESP32 smart home.
    /// Polls /status and updates bound lights/fans. VR toggles call /toggle on the ESP32.
    /// </summary>
    public class DigitalTwinManager : MonoBehaviour
    {
        [SerializeField]
        Esp32Client m_Esp32Client;

        [SerializeField]
        [Tooltip("Leave empty to auto-find every TwinDeviceBinding in the scene.")]
        TwinDeviceBinding[] m_DeviceBindings;

        readonly Dictionary<Esp32DeviceId, List<TwinDeviceBinding>> m_BindingLookup =
            new Dictionary<Esp32DeviceId, List<TwinDeviceBinding>>();

        void Awake()
        {
            if (m_Esp32Client == null)
                m_Esp32Client = GetComponent<Esp32Client>();

            if (m_Esp32Client == null)
                m_Esp32Client = FindObjectOfType<Esp32Client>();

            BuildLookup();
        }

        void OnEnable()
        {
            if (m_Esp32Client != null)
                m_Esp32Client.OnStatusUpdated += HandleStatusUpdated;
        }

        void OnDisable()
        {
            if (m_Esp32Client != null)
                m_Esp32Client.OnStatusUpdated -= HandleStatusUpdated;
        }

        void BuildLookup()
        {
            m_BindingLookup.Clear();

            if (m_DeviceBindings == null || m_DeviceBindings.Length == 0)
                m_DeviceBindings = FindObjectsOfType<TwinDeviceBinding>(true);

            foreach (var binding in m_DeviceBindings)
            {
                if (binding == null)
                    continue;

                if (!m_BindingLookup.TryGetValue(binding.DeviceId, out var bindings))
                {
                    bindings = new List<TwinDeviceBinding>();
                    m_BindingLookup[binding.DeviceId] = bindings;
                }

                bindings.Add(binding);
            }

            foreach (var pair in m_BindingLookup)
                Debug.Log($"[DigitalTwinManager] {pair.Key}: {pair.Value.Count} binding(s)");
        }

        void HandleStatusUpdated(Esp32DeviceStatus status)
        {
            foreach (var binding in m_DeviceBindings)
            {
                if (binding == null)
                    continue;

                var isOn = status.GetState(binding.DeviceId) == 1;
                binding.ApplyState(isOn);
            }
        }

        public void ToggleDevice(Esp32DeviceId deviceId)
        {
            if (m_Esp32Client == null)
            {
                Debug.LogError("[DigitalTwinManager] No Esp32Client assigned.");
                return;
            }

            var currentState = GetDeviceState(deviceId);
            var nextState = !currentState;

            ApplyLocalState(deviceId, nextState);
            m_Esp32Client.ToggleDevice(deviceId, nextState);
        }

        public void SetDevice(Esp32DeviceId deviceId, bool isOn)
        {
            if (m_Esp32Client == null)
            {
                Debug.LogError("[DigitalTwinManager] No Esp32Client assigned.");
                return;
            }

            ApplyLocalState(deviceId, isOn);
            m_Esp32Client.ToggleDevice(deviceId, isOn);
        }

        bool GetDeviceState(Esp32DeviceId deviceId)
        {
            if (m_BindingLookup.TryGetValue(deviceId, out var bindings) && bindings.Count > 0)
                return bindings.Any(binding => binding.IsOn);

            if (m_Esp32Client.LastStatus != null)
                return m_Esp32Client.LastStatus.GetState(deviceId) == 1;

            return false;
        }

        void ApplyLocalState(Esp32DeviceId deviceId, bool isOn)
        {
            if (!m_BindingLookup.TryGetValue(deviceId, out var bindings))
                return;

            foreach (var binding in bindings)
                binding.ApplyState(isOn);
        }
    }
}
