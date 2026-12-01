using UnityEngine;

public static class CatInput
{
    public static Vector2 Move
    {
        get
        {
            return Vector2.ClampMagnitude(
                new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        }
    }

    public static bool Sprint
    {
        get { return Input.GetKey(KeyCode.LeftShift); }
    }
}