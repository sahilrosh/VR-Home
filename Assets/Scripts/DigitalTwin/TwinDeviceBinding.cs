using UnityEngine;

namespace VRCooked.DigitalTwin
{
    /// <summary>
    /// Attach to a room light or fan in the 3D house. The manager drives this from ESP32 state.
    /// </summary>
    public class TwinDeviceBinding : MonoBehaviour
    {
        [SerializeField]
        Esp32DeviceId m_DeviceId;

        [Header("Lighting")]
        [SerializeField]
        Light m_Light;

        [SerializeField]
        float m_LightIntensityOn = 2f;

        [Header("Fan (spin when on, stop when off)")]
        [SerializeField]
        [Tooltip("The fan blades or child object that should rotate. Defaults to this transform.")]
        Transform m_FanRotor;

        [SerializeField]
        Vector3 m_FanRotationAxis = Vector3.up;

        [Header("Optional indicators")]
        [SerializeField]
        GameObject[] m_Indicators;

        const float k_FanSpinDegreesPerSecond = 360f;

        bool m_IsOn;
        float m_DefaultLightIntensity = 2f;

        public Esp32DeviceId DeviceId => m_DeviceId;
        public bool IsOn => m_IsOn;

        void Awake()
        {
            ResolveLightReference();
            ResolveFanReference();
        }

        void Reset()
        {
            ResolveLightReference();
            ResolveFanReference();
        }

        void ResolveLightReference()
        {
            if (m_Light != null)
                return;

            m_Light = GetComponent<Light>();
            if (m_Light == null)
                m_Light = GetComponentInChildren<Light>(true);
        }

        void Start()
        {
            if (m_Light != null)
            {
                m_DefaultLightIntensity = m_Light.intensity > 0f ? m_Light.intensity : m_LightIntensityOn;
                if (m_LightIntensityOn <= 0f)
                    m_LightIntensityOn = m_DefaultLightIntensity;
            }
        }

        void ResolveFanReference()
        {
            if (m_FanRotor != null)
                return;

            if (m_DeviceId == Esp32DeviceId.Fan1 || m_DeviceId == Esp32DeviceId.Fan2)
                m_FanRotor = transform;
        }

        void Update()
        {
            if (!m_IsOn || m_FanRotor == null)
                return;

            m_FanRotor.Rotate(
                m_FanRotationAxis.normalized,
                k_FanSpinDegreesPerSecond * Time.deltaTime,
                Space.Self);
        }

        public void ApplyState(bool isOn)
        {
            m_IsOn = isOn;

            if (m_Light == null)
                ResolveLightReference();

            if (m_FanRotor == null)
                ResolveFanReference();

            if (m_Light != null)
            {
                m_Light.enabled = isOn;
                m_Light.intensity = isOn ? m_LightIntensityOn : 0f;
            }

            SetActiveForAll(m_Indicators, isOn);
        }

        static void SetActiveForAll(GameObject[] objects, bool active)
        {
            if (objects == null)
                return;

            foreach (var obj in objects)
            {
                if (obj != null)
                    obj.SetActive(active);
            }
        }
    }
}
