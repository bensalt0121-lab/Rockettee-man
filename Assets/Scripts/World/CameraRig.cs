/*********************************************************************************************
 * COMPONENT OF: Main Camera (added by the game)
 * REQUIRED DEPENDENCIES: an orthographic camera, RocketeeGame, BuildMode
 * DESCRIPTION: Moves the camera for each part of the game: follows the player in the yard,
 *              shows the build grid (you can scroll up a tall rocket), and follows the rocket
 *              in flight. The faster the rocket goes, the more it zooms out and the more it
 *              looks ahead in the direction you fly. CameraRig.Shake() shakes the screen for
 *              hits and crashes (Settings can turn the shaking off).
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Zoom for very fast flights, looks where you fly, tall build area, demo view.
 *********************************************************************************************/
using UnityEngine;

public class CameraRig : MonoBehaviour
{
    public float yardSize = 5.5f;
    public float flightSize = 11f;
    public float maxFlightSize = 26f;
    // Extra zoom out per meter per second of speed
    public float speedZoom = 0.012f;
    // How far ahead it looks (most), in the direction the rocket flies
    public float maxLookAhead = 14f;
    public float yardHeight = 3.4f;
    public float smoothTime = 0.15f;

    private static float shakeStrength;
    private static float shakeTimeLeft;
    private const float ShakeLength = 0.35f;

    private Camera cam;
    private Vector3 velocity;
    private float sizeVelocity;
    private Vector3 steadyPosition;

    public static CameraRig Attach()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 0f, -10f);
        }
        cam.orthographic = true;
        // Far enough for the sky behind everything
        cam.farClipPlane = 1000f;
        CameraRig rig = cam.GetComponent<CameraRig>();
        if (rig == null)
            rig = cam.gameObject.AddComponent<CameraRig>();
        rig.cam = cam;
        rig.steadyPosition = cam.transform.position;
        return rig;
    }

    public static void Shake(float strength)
    {
        if (!Settings.ScreenShake)
            return;
        shakeStrength = Mathf.Max(shakeTimeLeft > 0f ? shakeStrength : 0f, strength);
        shakeTimeLeft = ShakeLength;
    }

    void LateUpdate()
    {
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || cam == null)
            return;

        Vector2 target = steadyPosition;
        float size = yardSize;
        float smooth = smoothTime;

        switch (game.State)
        {
            case GameState.Yard:
            case GameState.Factory:
                target = YardTarget(game);
                break;

            case GameState.Build:
                target = game.Build.CameraTarget;
                size = game.Build.CameraSize;
                smooth = 0.08f;
                break;

            case GameState.Flight:
            case GameState.Results:
            case GameState.Won:
                Rocket rocket = game.Rocket;
                if (rocket == null)
                    break;
                if (game.Demo)
                {
                    target = (Vector2)rocket.transform.position + Vector2.up * 3f;
                    size = flightSize;
                    break;
                }
                Vector2 flying = rocket.Body.linearVelocity;
                float speed = flying.magnitude;
                Vector2 ahead = speed > 1f ? flying / speed * Mathf.Min(maxLookAhead, speed * 0.025f) : Vector2.zero;
                target = rocket.DrawnCenter + ahead + Vector2.up * 2f;
                size = Mathf.Min(maxFlightSize, flightSize + speed * speedZoom);
                // Follows a fast rocket closely so it never leaves the screen
                smooth = 0.04f;
                break;
        }

        Vector3 goal = new Vector3(target.x, target.y, steadyPosition.z);
        steadyPosition = Vector3.SmoothDamp(steadyPosition, goal, ref velocity, smooth);
        // Very fast: no smoothing lag at all
        if ((goal - steadyPosition).sqrMagnitude > 400f)
            steadyPosition = goal;
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, size, ref sizeVelocity, 0.35f);

        Vector3 shake = Vector3.zero;
        if (shakeTimeLeft > 0f)
        {
            shakeTimeLeft -= Time.unscaledDeltaTime;
            shake = (Vector3)(Random.insideUnitCircle * shakeStrength * Mathf.Clamp01(shakeTimeLeft / ShakeLength));
        }
        transform.position = steadyPosition + shake;
    }

    // Follows the player left and right but never shows past the edge of the yard
    Vector2 YardTarget(RocketeeGame game)
    {
        float x = game.Player != null ? game.Player.transform.position.x : 0f;
        float halfWidth = yardSize * cam.aspect;
        float left = game.YardLeft + halfWidth;
        float right = game.YardRight - halfWidth;
        x = left <= right ? Mathf.Clamp(x, left, right) : (game.YardLeft + game.YardRight) * 0.5f;
        return new Vector2(x, game.GroundY + yardHeight);
    }

    // Jumps straight to the yard view (at the start and after a flight)
    public void Snap()
    {
        velocity = Vector3.zero;
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || cam == null)
            return;
        Vector2 target = YardTarget(game);
        steadyPosition = new Vector3(target.x, target.y, transform.position.z);
        transform.position = steadyPosition;
        cam.orthographicSize = yardSize;
    }
}
