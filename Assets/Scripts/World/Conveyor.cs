/*********************************************************************************************
 * COMPONENT OF: Conveyor (a child of the Factory, made by Factory.FixSize)
 * REQUIRED DEPENDENCIES: Factory, RocketeeGame, GameSave (the boxes), sprites conveyor_flat,
 *                        conveyor_slope, conveyor_end, delivery_box, sounds cash and
 *                        conveyor_loop
 * DESCRIPTION: The conveyor belt that comes out of the factory. It goes out flat, then bends
 *              down at 135 degrees to the ground, like the belt for suitcases at the airport.
 *              Every finished order rides out as a box with a picture of what is inside and
 *              waits at the end. Move your mouse over a waiting box to collect it (ka-ching!).
 *              The boxes are saved, so nothing is lost if you quit.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Longer belt (7 units flat), faster; the belt picture is not saved in the scene.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Conveyor : MonoBehaviour
{
    // How long the flat part of the belt is (units)
    public float beltLength = 7f;
    public float beltSpeed = 2.2f;
    public float boxSpacing = 0.85f;

    class Box
    {
        public Order order;
        public float distance;
        public Transform root;
        public SpriteRenderer look;
        public bool arrived;
    }

    private Vector2 start;
    private Vector2 bend;
    private Vector2 end;
    private float flatLength;
    private float length;
    private readonly List<Box> boxes = new List<Box>();
    private AudioSource motor;
    private Transform visuals;
    private SpriteRenderer barBack;
    private SpriteRenderer barFill;

    // Where the belt goes, from the hole in the factory wall to the ground (world points)
    public Vector2 End => end;
    public int Waiting
    {
        get
        {
            int count = 0;
            foreach (Box box in boxes)
                if (box.arrived) count++;
            return count;
        }
    }

    public void Build(Factory factory)
    {
        Vector2 size = factory.Size;
        Vector2 basePoint = factory.transform.position;
        start = basePoint + new Vector2(size.x * 0.5f - 0.3f, 1.3f);
        bend = start + new Vector2(beltLength, 0f);
        float drop = start.y - basePoint.y - 0.3f;
        end = bend + new Vector2(drop, -drop);
        flatLength = Vector2.Distance(start, bend);
        length = flatLength + Vector2.Distance(bend, end);

        // The picture is made again every time (a saved scene can't keep pictures made in code)
        Transform old = transform.Find("Belt");
        if (old != null)
        {
            if (Application.isPlaying)
                Destroy(old.gameObject);
            else
                DestroyImmediate(old.gameObject);
        }
        visuals = new GameObject("Belt").transform;
        visuals.SetParent(transform, false);
        // Shown in the editor but not saved in the scene (it is made again when you play), so the
        // scene file does not change every time
        if (!Application.isPlaying)
            visuals.gameObject.hideFlags = HideFlags.DontSaveInEditor;

        Sprite flat = SpriteLib.Get("conveyor_flat", new Color(0.25f, 0.25f, 0.28f), 32, 16);
        Sprite slope = SpriteLib.Get("conveyor_slope", new Color(0.25f, 0.25f, 0.28f), 32, 32);
        int flatPieces = Mathf.CeilToInt(flatLength);
        for (int i = 0; i < flatPieces; i++)
        {
            SpriteRenderer piece = SpriteLib.Show(visuals, "Flat", flat, new Vector2(1f, 0.5f), 3);
            // The belt surface is 4 pixels below the top of the picture
            piece.transform.position = new Vector3(start.x + 0.5f + i, start.y - 0.125f, 0f);
        }
        int slopePieces = Mathf.Max(1, Mathf.RoundToInt(drop));
        for (int i = 0; i < slopePieces; i++)
        {
            SpriteRenderer piece = SpriteLib.Show(visuals, "Slope", slope, Vector2.one, 3);
            piece.transform.position = new Vector3(bend.x + 0.5f + i, bend.y - 0.5f - i, 0f);
        }
        SpriteRenderer stopper = SpriteLib.Show(visuals, "End", SpriteLib.Get("conveyor_end", new Color(0.5f, 0.5f, 0.55f), 16, 16), Vector2.one * 0.5f, 4);
        stopper.transform.position = new Vector3(end.x + 0.3f, end.y + 0.1f, 0f);

        // Metal legs under the flat part
        for (float x = start.x + 0.6f; x < bend.x; x += 1.2f)
        {
            float ground = YardGround.TopAt(x);
            SpriteLib.Line(visuals, "Leg", new Vector2(x, start.y - 0.45f) - (Vector2)visuals.position, new Vector2(x, ground) - (Vector2)visuals.position, 0.1f, new Color(0.3f, 0.3f, 0.34f), 2);
        }

        // "Making..." bar above the hole in the wall
        barBack = SpriteLib.Show(visuals, "Making Bar", SpriteLib.Solid(new Color(0.05f, 0.05f, 0.1f, 0.85f)), new Vector2(1.6f, 0.22f), 9);
        barBack.transform.position = start + new Vector2(0.6f, 1.1f);
        barFill = SpriteLib.Show(visuals, "Making Fill", SpriteLib.Solid(new Color(0.35f, 0.9f, 0.45f)), new Vector2(1.5f, 0.14f), 10);
        barBack.enabled = barFill.enabled = false;
    }

    // A point on the belt, this far from the start
    Vector2 PointAt(float distance)
    {
        if (distance <= flatLength)
            return Vector2.Lerp(start, bend, distance / Mathf.Max(0.01f, flatLength));
        return Vector2.Lerp(bend, end, (distance - flatLength) / Mathf.Max(0.01f, length - flatLength));
    }

    void Awake()
    {
        if (!Application.isPlaying)
            return;
        motor = gameObject.AddComponent<AudioSource>();
        motor.clip = Sfx.Get("conveyor_loop");
        motor.loop = true;
        motor.playOnAwake = false;
        motor.volume = 0f;
    }

    void Update()
    {
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || !Application.isPlaying)
            return;

        SyncBoxes(game.Data);
        bool moving = MoveBoxes();
        ShowMakingBar(game.Data);

        if (motor != null && motor.clip != null)
        {
            float target = moving ? 0.35f * Settings.SoundVolume : 0f;
            motor.volume = Mathf.MoveTowards(motor.volume, target, Time.deltaTime);
            if (motor.volume > 0.01f && !motor.isPlaying)
                motor.Play();
            else if (motor.volume <= 0.01f && motor.isPlaying)
                motor.Stop();
        }

        if (game.State == GameState.Yard && !game.Paused)
            CheckMouse(game);
    }

    // One box for every finished order in the save
    void SyncBoxes(GameSave save)
    {
        for (int i = boxes.Count - 1; i >= 0; i--)
        {
            if (!save.boxes.Contains(boxes[i].order))
            {
                Destroy(boxes[i].root.gameObject);
                boxes.RemoveAt(i);
            }
        }
        foreach (Order order in save.boxes)
        {
            bool shown = false;
            foreach (Box box in boxes)
                shown |= box.order == order;
            if (!shown)
                boxes.Add(MakeBox(order));
        }
    }

    Box MakeBox(Order order)
    {
        Transform root = new GameObject("Box - " + order.Name).transform;
        root.SetParent(transform, false);
        SpriteRenderer look = SpriteLib.Show(root, "Look", SpriteLib.Get("delivery_box", new Color(0.75f, 0.55f, 0.3f), 24, 24), Vector2.one * 0.7f, 5);
        look.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        // A little picture of what is inside, on top of the box
        SpriteRenderer icon = SpriteLib.Show(root, "Inside", SpriteLib.Get(order.Sprite, Color.white), Vector2.one * 0.45f, 6);
        icon.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        return new Box { order = order, distance = 0f, root = root, look = look };
    }

    bool MoveBoxes()
    {
        bool moving = false;
        for (int i = 0; i < boxes.Count; i++)
        {
            Box box = boxes[i];
            // Boxes stop at the end, the next ones line up behind
            float stopAt = Mathf.Max(0f, length - i * boxSpacing);
            if (box.distance < stopAt)
            {
                box.distance = Mathf.Min(stopAt, box.distance + beltSpeed * Time.deltaTime);
                moving = true;
            }
            box.arrived = box.distance >= stopAt - 0.01f;
            box.root.position = PointAt(box.distance);
            // Waiting boxes bounce a little so you notice them
            float bounce = box.arrived ? 1f + Mathf.Abs(Mathf.Sin(Time.time * 4f + i)) * 0.12f : 1f;
            SpriteLib.Fit(box.look, Vector2.one * 0.7f * bounce);
        }
        return moving;
    }

    void ShowMakingBar(GameSave save)
    {
        bool making = save.orders.Count > 0;
        barBack.enabled = barFill.enabled = making;
        if (!making)
            return;
        Order order = save.orders[0];
        float total = order.makeTime > 0f ? order.makeTime : PartCatalog.MakeTime(RocketeeGame.Instance.PriceFor(order));
        float done = Mathf.Clamp01(1f - order.timeLeft / Mathf.Max(0.01f, total));
        SpriteLib.Fit(barFill, new Vector2(1.5f * done, 0.14f));
        barFill.transform.position = (Vector2)barBack.transform.position + new Vector2(-0.75f + 0.75f * done, 0f);
    }

    // Mouse over a waiting box: collect it
    void CheckMouse(RocketeeGame game)
    {
        Mouse mouse = Mouse.current;
        Camera cam = Camera.main;
        if (mouse == null || cam == null)
            return;
        Vector2 world = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        foreach (Box box in boxes)
        {
            if (!box.arrived)
                continue;
            if (Vector2.Distance(world, (Vector2)box.root.position + Vector2.up * 0.4f) < 0.65f)
            {
                game.CollectBox(box.order, box.root.position);
                return;
            }
        }
    }
}
