using UnityEngine;
using System.Collections.Generic;
namespace RPG.Core
{
    public class InputRouter : MonoBehaviour
    {
        public static InputRouter Instance { get; private set; }
        readonly Stack<InputContext> _stack = new Stack<InputContext>();
        public InputContext Current => _stack.Count > 0 ? _stack.Peek() : InputContext.Gameplay;

        public Vector2 MoveAxis { get; private set; }
        public Vector2 LookAxis { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool AttackReleased { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool DashPressed { get; private set; }
        public float ZoomDelta { get; private set; }
        public bool AltFreeCursor { get; private set; }
        public bool InventoryPressed { get; private set; }
        public bool EquipmentPressed { get; private set; }
        public bool EscapePressed { get; private set; }
        public bool InteractPressed { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _stack.Push(InputContext.Gameplay);
        }

        public void PushContext(InputContext ctx)
        {
            _stack.Push(ctx);
            ApplyCursor();
        }
        public void PopContext()
        {
            if (_stack.Count > 1) _stack.Pop();
            ApplyCursor();
        }

        void ApplyCursor()
        {
            bool gameplay = Current == InputContext.Gameplay && !AltFreeCursor;
            Cursor.lockState = gameplay ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gameplay;
        }

        void Update()
        {
            bool g = Current == InputContext.Gameplay;
            MoveAxis = g ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
            LookAxis = g && !AltFreeCursor ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) : Vector2.zero;
            JumpPressed = g && Input.GetKeyDown(KeyCode.Space);
            AttackPressed = g && Input.GetMouseButtonDown(0);
            AttackHeld = g && Input.GetMouseButton(0);
            AttackReleased = g && Input.GetMouseButtonUp(0);
            SprintHeld = g && (Input.GetKey(KeyCode.LeftShift) || Input.GetMouseButton(1));
            DashPressed = g && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetMouseButtonDown(1));
            ZoomDelta = g ? Input.GetAxis("Mouse ScrollWheel") : 0f;
            AltFreeCursor = g && Input.GetKey(KeyCode.LeftAlt);
            if (g && AltFreeCursor) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (g) ApplyCursor();

            InventoryPressed = Input.GetKeyDown(KeyCode.B);
            EquipmentPressed = Input.GetKeyDown(KeyCode.C);
            EscapePressed = Input.GetKeyDown(KeyCode.Escape);
            InteractPressed = (g || Current == InputContext.Dialogue) && Input.GetKeyDown(KeyCode.F);
        }
    }
}
