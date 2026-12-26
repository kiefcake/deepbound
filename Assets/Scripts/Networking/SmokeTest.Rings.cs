using System.Collections;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private IEnumerator CheckStraightFronts()
        {
            // Fast enough that every frame carries the front further than its own width, as a long frame does at normal speed.
            const float speed = 400f, reach = 12f;
            var keeper = BossBrain.Active;
            var director = DungeonDirector.Instance;
            var room = layout.BossRoom;
            var you = local.GetComponent<Health>();
            if (keeper == null || room == null)
            {
                Log("straight fronts", "boss " + (keeper != null) + ", boss room " + (room != null), false);
                yield break;
            }
            bool slept = keeper.Dormant;
            keeper.Dormant = true;
            director.ServerDebugEndShifts();
            you.ServerSetFraction(1f);
            var at = local.transform.position;
            var dir = Vector3.forward;

            int walls0 = keeper.WallHits;
            keeper.ServerDebugFireWall(at + dir * 3f, dir, speed, reach);
            yield return new WaitForSeconds(0.3f);
            int wallBehind = keeper.WallHits - walls0;
            keeper.ServerDebugFireWall(at - dir * reach / 2f, dir, speed, reach);
            yield return new WaitForSeconds(0.3f);
            int wallAcross = keeper.WallHits - walls0 - wallBehind;

            you.ServerSetFraction(1f);
            at = local.transform.position;
            int surges0 = director.ArenaShiftHits;
            director.ServerDebugSurge(at + dir * 4f, dir, reach, speed);
            yield return new WaitForSeconds(0.5f);
            int surgeBehind = director.ArenaShiftHits - surges0;
            director.ServerDebugSurge(at - dir * reach / 2f, dir, reach, speed);
            yield return new WaitForSeconds(0.5f);
            int surgeAcross = director.ArenaShiftHits - surges0 - surgeBehind;

            director.ServerDebugEndShifts();
            keeper.Dormant = slept;
            local.GetComponent<PlayerDebuffs>().ServerCleanse();
            you.ServerSetFraction(1f);
            Log("straight fronts", "wall across you hits " + wallAcross + ", starting past you " + wallBehind + "; surge across you hits " + surgeAcross + ", starting past you " + surgeBehind
                + ", in the boss room " + room.Contains(local.transform.position, 0f) + ", targetable " + local.GetComponent<PlayerLife>().Targetable,
                wallAcross == 1 && wallBehind == 0 && surgeAcross == 1 && surgeBehind == 0);
        }

        private IEnumerator CheckExpandingRings()
        {
            const float speed = 8f, reach = 14f, off = 5f, pause = 1.2f;
            var life = local.GetComponent<PlayerLife>();
            var origin = local.transform.position + Vector3.forward * off;

            var skipped = new ExpandingRing(origin, speed, reach, Time.time);
            var jumped = new ExpandingRing(origin + Vector3.down, speed, reach, Time.time);
            skipped.Advance();
            jumped.Advance();
            bool early = skipped.Strikes(life, out _);
            yield return new WaitForSeconds(pause);
            skipped.Advance();
            jumped.Advance();
            bool struck = skipped.Strikes(life, out _), twice = skipped.Strikes(life, out _), over = jumped.Strikes(life, out _);

            var passed = new ExpandingRing(origin, speed, reach, Time.time - pause);
            passed.Advance();
            yield return null;
            passed.Advance();
            bool behind = passed.Strikes(life, out _);

            Log("expanding rings", "early " + early + ", one long frame across you strikes " + struck + ", twice " + twice + ", jumped over strikes " + over + ", already past strikes " + behind + ", targetable " + life.Targetable,
                !early && struck && !twice && !over && !behind);
        }
    }
}
