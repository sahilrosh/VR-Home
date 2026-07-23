using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VRCooked.DigitalTwin
{
    /// <summary>
    /// Wall switch: works with mouse click (laptop) and XR controllers (poke / ray select).
    /// Collider and XR Simple Interactable are created automatically if missing.
    /// </summary>
    public class TwinSwitchInteractable : MonoBehaviour
    {
        [SerializeField]
        DigitalTwinManager m_Manager;

        [SerializeField]
        Esp32Client m_Client;

        [SerializeField]
        Esp32DeviceId m_DeviceId;

        [Header("Optional switch visuals")]
        [SerializeField]
        Transform m_ToggleHandle;

        [SerializeField]
        float m_OnAngle = -15f;

        [SerializeField]
        float m_OffAngle = 15f;

        [SerializeField]
        Vector3 m_ToggleAxis = Vector3.right;

        [SerializeField]
        Renderer m_StatusRenderer;

        [SerializeField]
        Color m_OnColor = new Color(0.85f, 0.95f, 0.7f);

        [SerializeField]
        Color m_OffColor = new Color(0.75f, 0.75f, 0.75f);

        XRSimpleInteractable m_Interactable;
        bool m_IsOn;
        Quaternion m_ToggleRestRotation;
        float m_LastToggleTime;

        const float k_ToggleCooldown = 0.25f;

        public Esp32DeviceId DeviceId => m_DeviceId;

        void Awake()
        {
            if (m_Manager == null)
                m_Manager = FindObjectOfType<DigitalTwinManager>();

            if (m_Client == null)
                m_Client = FindObjectOfType<Esp32Client>();

            if (m_ToggleHandle != null)
                m_ToggleRestRotation = m_ToggleHandle.localRotation;

            EnsureCollider();
            EnsureXRInteractable();
        }

        void OnEnable()
        {
            if (m_Interactable != null)
                m_Interactable.selectEntered.AddListener(OnXRSelectEntered);

            if (m_Client != null)
                m_Client.OnStatusUpdated += HandleStatusUpdated;
        }

        void Start()
        {
            if (m_Client != null && m_Client.LastStatus != null)
                ApplyVisual(m_Client.LastStatus.GetState(m_DeviceId) == 1);
        }

        void OnDisable()
        {
            if (m_Interactable != null)
                m_Interactable.selectEntered.RemoveListener(OnXRSelectEntered);

            if (m_Client != null)
                m_Client.OnStatusUpdated -= HandleStatusUpdated;
        }

        void Update()
        {
            if (!WasMousePressedThisFrame())
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            var camera = GetActiveCamera();
            if (camera == null)
                return;

            var ray = camera.ScreenPointToRay(GetMouseScreenPosition());
            if (!Physics.Raycast(ray, out var hit, 100f))
                return;

            if (!IsHitOnThisSwitch(hit.collider))
                return;

            TryToggle();
        }

        void OnXRSelectEntered(SelectEnterEventArgs args)
        {
            TryToggle();
        }

        void HandleStatusUpdated(Esp32DeviceStatus status)
        {
            ApplyVisual(status.GetState(m_DeviceId) == 1);
        }

        void TryToggle()
        {
            if (Time.time - m_LastToggleTime < k_ToggleCooldown)
                return;

            m_LastToggleTime = Time.time;
            ToggleDevice();
        }

        void ToggleDevice()
        {
            if (m_Manager == null)
            {
                Debug.LogError($"[TwinSwitchInteractable] No DigitalTwinManager found for {name}.");
                return;
            }

            Debug.Log($"[TwinSwitchInteractable] Toggling {m_DeviceId} from {name}");
            m_Manager.ToggleDevice(m_DeviceId);
        }

        void ApplyVisual(bool isOn)
        {
            m_IsOn = isOn;

            if (m_ToggleHandle != null)
            {
                var angle = isOn ? m_OnAngle : m_OffAngle;
                m_ToggleHandle.localRotation = m_ToggleRestRotation * Quaternion.AngleAxis(angle, m_ToggleAxis.normalized);
            }

            if (m_StatusRenderer != null)
                m_StatusRenderer.material.color = isOn ? m_OnColor : m_OffColor;
        }

        bool IsHitOnThisSwitch(Collider collider)
        {
            if (collider == null)
                return false;

            return collider.transform == transform || collider.transform.IsChildOf(transform);
        }

        void EnsureCollider()
        {
            foreach (var meshCollider in GetComponents<MeshCollider>())
            {
                if (meshCollider.sharedMesh == null)
                    Destroy(meshCollider);
            }

            if (HasUsableCollider(GetComponents<Collider>()))
                return;

            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                var fallback = gameObject.AddComponent<BoxCollider>();
                fallback.size = Vector3.one * 0.15f;
                return;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            var box = gameObject.AddComponent<BoxCollider>();
            box.center = transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(transform.lossyScale.x, 0.001f),
                bounds.size.y / Mathf.Max(transform.lossyScale.y, 0.001f),
                bounds.size.z / Mathf.Max(transform.lossyScale.z, 0.001f));
        }

        void EnsureXRInteractable()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            if (m_Interactable == null)
                m_Interactable = gameObject.AddComponent<XRSimpleInteractable>();

            m_Interactable.colliders.Clear();
            foreach (var collider in GetComponentsInChildren<Collider>())
                m_Interactable.colliders.Add(collider);
        }

        static Camera GetActiveCamera()
        {
            var main = Camera.main;
            if (main != null && main.enabled)
                return main;

            var cameras = FindObjectsOfType<Camera>();
            foreach (var camera in cameras)
            {
                if (camera.enabled && camera.gameObject.activeInHierarchy)
                    return camera;
            }

            return null;
        }

        static bool WasMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                return Mouse.current.leftButton.wasPressedThisFrame;
#endif
            return Input.GetMouseButtonDown(0);
        }

        static Vector3 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();
#endif
            return Input.mousePosition;
        }

        static bool HasUsableCollider(Collider[] colliders)
        {
            foreach (var collider in colliders)
            {
                if (collider is MeshCollider meshCollider && meshCollider.sharedMesh == null)
                    continue;

                return true;
            }

            return false;
        }
    }
}
