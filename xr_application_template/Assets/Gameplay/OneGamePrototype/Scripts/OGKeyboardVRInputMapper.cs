using BNG;
using UnityEngine;

namespace OneGamePrototype {

    public class OGKeyboardVRInputMapper : MonoBehaviour {
        public bool enableKeyboardMapping = true;
        public bool editorOnly = true;
        public bool useMouseButtons = true;

        public KeyCode leftGripKey = KeyCode.Q;
        public KeyCode leftTriggerKey = KeyCode.Alpha1;
        public KeyCode leftThumbstickKey = KeyCode.Z;
        public KeyCode xButtonKey = KeyCode.X;
        public KeyCode yButtonKey = KeyCode.C;

        public KeyCode rightGripKey = KeyCode.E;
        public KeyCode rightTriggerKey = KeyCode.Mouse0;
        public KeyCode rightThumbstickKey = KeyCode.V;
        public KeyCode aButtonKey = KeyCode.Space;
        public KeyCode bButtonKey = KeyCode.LeftShift;

        public KeyCode startButtonKey = KeyCode.Return;
        public KeyCode backButtonKey = KeyCode.Tab;

        public KeyCode leftStickUpKey = KeyCode.T;
        public KeyCode leftStickDownKey = KeyCode.G;
        public KeyCode leftStickLeftKey = KeyCode.F;
        public KeyCode leftStickRightKey = KeyCode.H;

        public KeyCode rightStickUpKey = KeyCode.UpArrow;
        public KeyCode rightStickDownKey = KeyCode.DownArrow;
        public KeyCode rightStickLeftKey = KeyCode.LeftArrow;
        public KeyCode rightStickRightKey = KeyCode.RightArrow;

        bool previousLeftGrip;
        bool previousLeftTrigger;
        bool previousLeftThumbstick;
        bool previousRightGrip;
        bool previousRightTrigger;
        bool previousRightThumbstick;
        bool previousA;
        bool previousB;
        bool previousX;
        bool previousY;
        bool previousStart;
        bool previousBack;

        void Update() {
            if (!enableKeyboardMapping) {
                return;
            }

            if (editorOnly && !Application.isEditor) {
                return;
            }

            var input = InputBridge.Instance;
            if (input == null) {
                return;
            }

            bool leftGrip = KeyHeld(leftGripKey);
            bool leftTrigger = KeyHeld(leftTriggerKey);
            bool leftThumbstick = KeyHeld(leftThumbstickKey);
            bool rightGrip = KeyHeld(rightGripKey) || (useMouseButtons && Input.GetMouseButton(1));
            bool rightTrigger = KeyHeld(rightTriggerKey) || (useMouseButtons && Input.GetMouseButton(0));
            bool rightThumbstick = KeyHeld(rightThumbstickKey);
            bool a = KeyHeld(aButtonKey);
            bool b = KeyHeld(bButtonKey);
            bool x = KeyHeld(xButtonKey);
            bool y = KeyHeld(yButtonKey);
            bool start = KeyHeld(startButtonKey);
            bool back = KeyHeld(backButtonKey);

            input.LeftGrip = leftGrip ? 1f : 0f;
            input.LeftGripDown = leftGrip && !previousLeftGrip;

            input.LeftTrigger = leftTrigger ? 1f : 0f;
            input.LeftTriggerDown = leftTrigger && !previousLeftTrigger;
            input.LeftTriggerUp = !leftTrigger && previousLeftTrigger;

            input.LeftThumbstick = leftThumbstick;
            input.LeftThumbstickDown = leftThumbstick && !previousLeftThumbstick;
            input.LeftThumbstickUp = !leftThumbstick && previousLeftThumbstick;
            input.LeftThumbstickAxis = BuildAxis(leftStickLeftKey, leftStickRightKey, leftStickDownKey, leftStickUpKey);

            input.RightGrip = rightGrip ? 1f : 0f;
            input.RightGripDown = rightGrip && !previousRightGrip;

            input.RightTrigger = rightTrigger ? 1f : 0f;
            input.RightTriggerDown = rightTrigger && !previousRightTrigger;
            input.RightTriggerUp = !rightTrigger && previousRightTrigger;

            input.RightThumbstick = rightThumbstick;
            input.RightThumbstickDown = rightThumbstick && !previousRightThumbstick;
            input.RightThumbstickUp = !rightThumbstick && previousRightThumbstick;
            input.RightThumbstickAxis = BuildAxis(rightStickLeftKey, rightStickRightKey, rightStickDownKey, rightStickUpKey);

            input.AButton = a;
            input.AButtonDown = a && !previousA;
            input.AButtonUp = !a && previousA;

            input.BButton = b;
            input.BButtonDown = b && !previousB;
            input.BButtonUp = !b && previousB;

            input.XButton = x;
            input.XButtonDown = x && !previousX;
            input.XButtonUp = !x && previousX;

            input.YButton = y;
            input.YButtonDown = y && !previousY;
            input.YButtonUp = !y && previousY;

            input.StartButton = start;
            input.StartButtonDown = start && !previousStart;
            input.BackButton = back;
            input.BackButtonDown = back && !previousBack;

            previousLeftGrip = leftGrip;
            previousLeftTrigger = leftTrigger;
            previousLeftThumbstick = leftThumbstick;
            previousRightGrip = rightGrip;
            previousRightTrigger = rightTrigger;
            previousRightThumbstick = rightThumbstick;
            previousA = a;
            previousB = b;
            previousX = x;
            previousY = y;
            previousStart = start;
            previousBack = back;
        }

        bool KeyHeld(KeyCode key) {
            if (key == KeyCode.None) {
                return false;
            }

            return Input.GetKey(key);
        }

        Vector2 BuildAxis(KeyCode left, KeyCode right, KeyCode down, KeyCode up) {
            Vector2 axis = Vector2.zero;
            if (KeyHeld(left)) {
                axis.x -= 1f;
            }

            if (KeyHeld(right)) {
                axis.x += 1f;
            }

            if (KeyHeld(down)) {
                axis.y -= 1f;
            }

            if (KeyHeld(up)) {
                axis.y += 1f;
            }

            return axis.sqrMagnitude > 1f ? axis.normalized : axis;
        }
    }
}
