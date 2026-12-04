/*********************************************************************************************
 * COMPONENT OF: the meteors you can see (made and reused by MeteorField)
 * REQUIRED DEPENDENCIES: Rigidbody 2D (kinematic), Circle Collider 2D (trigger), RocketPart,
 *                        sprites meteor_1-4, fireball, space_dust
 * DESCRIPTION: The picture and hit box of one space rock. MeteorField keeps all the rocks as
 *              plain data (so thousands of them cost nothing) and only gives a Meteor object
 *              to the rocks near the camera. When it touches the rocket it damages the part it
 *              hit (bigger rocks hit harder) and slows the rocket down a little. Small rocks hit
 *              at high speed get crushed: no slow down, but more damage to the part.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Reused views for the meteor field, random sizes, space dust, fireballs.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum HazardKind { Meteor, Dust, Fireball }

public class Meteor : MonoBehaviour
{
    public SpaceRock Rock { get; private set; }

    private Rigidbody2D body;
    private CircleCollider2D circle;
    private SpriteRenderer look;
    private Light2D glow;

    public static Meteor Create(Transform holder)
    {
        GameObject go = new GameObject("Meteor");
        go.transform.SetParent(holder, false);
        Meteor meteor = go.AddComponent<Meteor>();
        meteor.look = SpriteLib.Show(go.transform, "Look", null, Vector2.one, 7);
        meteor.circle = go.AddComponent<CircleCollider2D>();
        meteor.circle.isTrigger = true;
        meteor.body = go.AddComponent<Rigidbody2D>();
        meteor.body.bodyType = RigidbodyType2D.Kinematic;
        meteor.body.interpolation = RigidbodyInterpolation2D.Interpolate;
        go.SetActive(false);
        return meteor;
    }

    // Shows this rock
    public void Show(SpaceRock rock, Sprite sprite, Vector2 position, float angle)
    {
        Rock = rock;
        gameObject.SetActive(true);
        look.sprite = sprite;
        SpriteLib.Fit(look, Vector2.one * rock.size);
        look.color = rock.kind == HazardKind.Dust ? new Color(0.85f, 0.85f, 0.9f) : Color.white;
        circle.radius = rock.size * 0.42f;
        circle.enabled = true;
        body.position = position;
        body.rotation = angle;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));

        // Fireballs glow
        bool shine = rock.kind == HazardKind.Fireball && Settings.Lights;
        if (shine && glow == null)
        {
            glow = gameObject.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.15f);
            glow.intensity = 1.4f;
        }
        if (glow != null)
        {
            glow.enabled = shine;
            glow.pointLightOuterRadius = rock.size * 3f;
        }
    }

    public void Hide()
    {
        // The rock forgets this picture, so a reused picture is never moved by an old rock
        if (Rock != null && Rock.view == this)
            Rock.view = null;
        Rock = null;
        gameObject.SetActive(false);
    }

    public void MoveTo(Vector2 position, float angle)
    {
        body.MovePosition(position);
        body.MoveRotation(angle);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        RocketPart part = other.GetComponent<RocketPart>();
        if (part != null)
            HitRocket(part);
    }

    // Touched the rocket (from the trigger, or found by the rocket's sweep at high speed)
    public void HitRocket(RocketPart part)
    {
        SpaceRock rock = Rock;
        if (rock == null || rock.gone || part == null || part.Rocket == null || !part.Rocket.Flying || part.Rocket.Crashed)
            return;

        RocketeeGame game = RocketeeGame.Instance;
        Rocket rocket = part.Rocket;
        rock.gone = true;
        circle.enabled = false;
        if (game != null)
            game.Data.meteorsHit++;

        bool crushed = game != null && rock.kind == HazardKind.Meteor && rock.size < 1f && rocket.Speed >= game.crushAtSpeed;
        if (crushed)
        {
            part.TakeHit(game.crushDamage);
            game.UI.Say("CRUSHED IT!", 0.8f);
            Sfx.PlayAt(Sfx.Has("crush") ? "crush" : "crate_break", transform.position, 0.8f);
        }
        else
        {
            part.TakeHit(rock.Damage);
            if (game != null && rock.kind != HazardKind.Dust)
                rocket.SlowDown(game.slowdownPerSize * rock.size);
            Sfx.PlayAt(rock.size >= 2.5f && Sfx.Has("impact_big") ? "impact_big" : rock.kind == HazardKind.Fireball ? "explosion" : "hit", transform.position, rock.kind == HazardKind.Dust ? 0.4f : 0.9f);
        }

        if (game != null)
            game.Effects.Burst(transform.position, rock.Color, rock.kind == HazardKind.Dust ? 4 : crushed ? 16 : 10);
        Hide();
    }

    // Blown up by the meteor zapper
    public void Zap()
    {
        if (Rock == null)
            return;
        Rock.gone = true;
        if (RocketeeGame.Instance != null)
            RocketeeGame.Instance.Effects.Burst(transform.position, Rock.Color, 14);
        Hide();
    }
}
