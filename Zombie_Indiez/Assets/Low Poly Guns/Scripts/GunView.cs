using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GunView : MonoBehaviour
{
    Vector3 baseScale = new Vector3(0.7f, 0.7f, 0.7f);
    bool isPhone = false, isFirst = true;
    float zRot = 0, yRot = 0;
    Vector3 startPos;
    private void OnEnable()
    {
        transform.localScale = baseScale;
        if (SystemInfo.deviceType == DeviceType.Handheld)
            isPhone = true;
        isFirst = true;
    }
    void Update()
    {
        if (isPhone)
        {
            if (TryGetPrimaryTouchPosition(out Vector2 touchPosition))
            {
                if (isFirst)
                {
                    isFirst = false;
                    startPos = touchPosition;
                    return;
                }
                else
                {
                    zRot += (touchPosition.y - startPos.y) * 0.09f;
                    zRot = Mathf.Clamp(zRot, -55, 55);
                    yRot += (touchPosition.x - startPos.x) * 0.25f;
                    //yRot = Mathf.Clamp(yRot, -75, 75);
                    startPos = touchPosition;
                }
                ScaleUp();
            }
            else
            {
                isFirst = true;
                zRot = Mathf.Lerp(zRot, 0, 0.08f);
                yRot = Mathf.Lerp(yRot, 0, 0.08f);
                ScaleDown();
            }
            transform.eulerAngles = new Vector3(0, 90 + yRot, zRot);
        }
        else
        {
            if (TryGetLeftMousePosition(out Vector2 mousePosition))
            {
                if (isFirst)
                {
                    isFirst = false;
                    startPos = mousePosition;
                    return;
                }
                else
                {
                    zRot += (mousePosition.y - startPos.y) * 0.1f;
                    zRot = Mathf.Clamp(zRot, -55, 55);
                    yRot += (mousePosition.x - startPos.x) * 0.3f;
                    //yRot = Mathf.Clamp(yRot, -55, 55);
                    startPos = mousePosition;
                }
                ScaleUp();
            }
            else
            {
                isFirst = true;
                zRot = Mathf.Lerp(zRot, 0, 0.2f);
                yRot = Mathf.Lerp(yRot, 0, 0.2f);
                ScaleDown();
            }
            transform.eulerAngles = new Vector3(0, 90 + yRot, zRot);
        }
    }

    static bool TryGetPrimaryTouchPosition(out Vector2 position)
    {
#if ENABLE_INPUT_SYSTEM
        var touchscreen = Touchscreen.current;
        if (touchscreen != null && touchscreen.primaryTouch.press.isPressed)
        {
            position = touchscreen.primaryTouch.position.ReadValue();
            return true;
        }
        position = default;
        return false;
#else
        if (Input.touchCount > 0)
        {
            position = Input.GetTouch(0).position;
            return true;
        }
        position = default;
        return false;
#endif
    }

    static bool TryGetLeftMousePosition(out Vector2 position)
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            position = mouse.position.ReadValue();
            return true;
        }
        position = default;
        return false;
#else
        if (Input.GetMouseButton(0))
        {
            position = Input.mousePosition;
            return true;
        }
        position = default;
        return false;
#endif
    }

    void ScaleUp()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, 0.075f);
    }
    void ScaleDown()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale, 0.075f);
    }
}
