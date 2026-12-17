using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GunsMenu : MonoBehaviour
{
    public GameObject Buttons;
    public GameObject[] Guns;
    int currentGun = 0;
    void Start()
    {
        Guns[0].SetActive(true);
    }

    public void NextGun()
    {
        Guns[currentGun ].SetActive(false);
        currentGun++;
        if (currentGun >= Guns.Length)
            currentGun = 0;
        Guns[currentGun].SetActive(true);
    }
    public void PreviousGun()
    {
        Guns[currentGun].SetActive(false);
        currentGun--;
        if (currentGun < 0)
            currentGun = Guns.Length - 1;
        Guns[currentGun].SetActive(true);
    }
    private void Update()
    {
        if (Buttons == null)
            return;

        if (WasPointerPressedOutsideUI())
        {
            Buttons.SetActive(false);
        }
        else if (!IsAnyPointerHeld())
        {
            Buttons.SetActive(true);
        }
    }

    static bool WasPointerPressedOutsideUI()
    {
        var eventSystem = EventSystem.current;
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            if (eventSystem == null || !eventSystem.IsPointerOverGameObject())
                return true;
        }

        var touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var primaryTouch = touchscreen.primaryTouch;
            if (primaryTouch.press.wasPressedThisFrame)
            {
                int touchId = primaryTouch.touchId.ReadValue();
                if (eventSystem == null || !eventSystem.IsPointerOverGameObject(touchId))
                    return true;
            }
        }
        return false;
#else
        if (Input.GetMouseButtonDown(0) && (eventSystem == null || !eventSystem.IsPointerOverGameObject()))
            return true;

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began &&
            (eventSystem == null || !eventSystem.IsPointerOverGameObject(Input.GetTouch(0).fingerId)))
            return true;

        return false;
#endif
    }

    static bool IsAnyPointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
            return true;

        var touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.isPressed)
                    return true;
            }
        }
        return false;
#else
        return Input.touchCount > 0 || Input.GetMouseButton(0);
#endif
    }
}
