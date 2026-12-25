using System.Collections;
using System.Linq;
using Deepbound.Combat;
using Deepbound.Progression;
using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        public void ClassDps(NetworkLauncher launcher) => StartCoroutine(ClassDpsSequence(launcher));

        private IEnumerator ClassDpsSequence(NetworkLauncher launcher)
        {
            launcher.StartHost();
            yield return new WaitForSeconds(3f);
            var me = NetworkPlayer.Local;
            if (me != null) yield return ClassDpsTable(me, me.GetComponent<PlayerProgress>());
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        private IEnumerator ClassDpsTable(NetworkPlayer me, PlayerProgress progressMe)
        {
            var dummy = FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None).Select(d => d.GetComponent<Health>()).OrderBy(d => d.transform.position.z).FirstOrDefault();
            if (dummy == null) { Log("class dps", "no training dummy", false); yield break; }
            var motor = me.GetComponent<FirstPersonMotor>();
            var hp = me.GetComponent<Health>();

            FirstPersonMotor.BotControl = true;
            float dealt = 0f;
            int landed = 0;
            var struckWhat = new System.Collections.Generic.Dictionary<string, int>();
            System.Action<Health, float, ulong> count = (h, amount, from) =>
            {
                if (from != me.NetworkObjectId) return;
                if (h == dummy) { dealt += amount; landed++; }
                string k = h == dummy ? "dummy" : h.name + "@" + Vector3.Distance(h.transform.position, dummy.transform.position).ToString("F1");
                struckWhat.TryGetValue(k, out int c); struckWhat[k] = c + 1;
            };
            Health.ServerAnyDamaged += count;

            var byTag = new System.Collections.Generic.Dictionary<string, float>();
            System.Action<Health, float, ulong, string> tagged = (h, lost, from, tag) =>
            {
                if (h != dummy) return;
                string k = (tag ?? "untagged") + (from == me.NetworkObjectId ? "" : "/from " + from);
                byTag.TryGetValue(k, out float v); byTag[k] = v + lost;
            };
            Health.ServerHitTagged += tagged;
            var rows = new System.Collections.Generic.List<string>();
            bool allHit = true;

            int level0 = progressMe.WeaponLevel.Value; byte path0 = progressMe.WeaponPath.Value;
            foreach (Classes.ClassId id in System.Enum.GetValues(typeof(Classes.ClassId)))
            for (int path = 0; path <= Classes.WeaponPaths.Count; path++)
            {
                progressMe.ClassId.Value = id;
                progressMe.WeaponPath.Value = (byte)path;
                progressMe.WeaponLevel.Value = path == 0 ? 0 : Classes.WeaponPaths.MasteryLevel;
                string pathName = path == 0 ? "base" : Classes.WeaponPaths.Name(id, path);
                yield return new WaitForSeconds(0.4f);
                bool melee = id == Classes.ClassId.Knight || id == Classes.ClassId.Rogue || id == Classes.ClassId.Flagellant;
                float range = melee ? 1.7f : 7f;
                var at = dummy.transform.position + Vector3.back * (range + dummy.BodyRadius);
                at.y = me.transform.position.y;
                motor.Teleport(at, Quaternion.LookRotation(Vector3.forward));
                var eye = at + Vector3.up * 1.6f;
                motor.SetPitch(Mathf.Atan2(eye.y - dummy.Center.y, Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(dummy.Center.x, 0f, dummy.Center.z))) * Mathf.Rad2Deg);
                foreach (var kit in me.GetComponents<IClassKit>()) kit.RestoreResource(1f);
                yield return new WaitForSeconds(0.4f);
                dealt = 0f;
                landed = 0;
                struckWhat.Clear();
                byTag.Clear();
                var rogueKit = me.GetComponent<RogueKit>();
                int flourish0 = rogueKit != null ? rogueKit.Flourishes : 0;

                dummy.ServerSetFraction(1f);

                float hold = id == Classes.ClassId.Ranger ? 1.0f : 0.4f;
                float t0 = Time.time;
                while (Time.time - t0 < 6f)
                {
                    UI.Binds.BotSetPrimary(true);
                    float until = Time.time + hold;
                    while (Time.time < until) { hp.ServerSetFraction(1f); yield return null; }
                    UI.Binds.BotSetPrimary(false);
                    float rel = Time.time + 0.08f;
                    while (Time.time < rel) yield return null;
                }
                yield return new WaitForSeconds(0.6f);
                float dps = dealt / 6f;
                rows.Add(id + "/" + pathName + " " + dps.ToString("F1"));
                Debug.Log("[ClassDps] " + id + " | " + pathName + " | " + (melee ? "melee" : "ranged") + " | " + dealt.ToString("F0") + " in 6 s | " + dps.ToString("F1") + " dps | " + landed + " hits" + (id == Classes.ClassId.Rogue && rogueKit != null ? ", flourishes " + (rogueKit.Flourishes - flourish0) : "") + ", path " + progressMe.WeaponPath.Value + " lvl " + progressMe.WeaponLevel.Value + ", struck " + string.Join(" ", struckWhat.Select(kv => kv.Key + " x" + kv.Value)) + ", by tag " + string.Join(" ", byTag.Select(kv => kv.Key + " " + kv.Value.ToString("F0"))));
                if (dealt <= 0f) allHit = false;
            }
            Health.ServerAnyDamaged -= count;
            Health.ServerHitTagged -= tagged;
            progressMe.WeaponPath.Value = path0;
            progressMe.WeaponLevel.Value = level0;
            FirstPersonMotor.BotControl = false;
            motor.SetPitch(0f);
            Log("class dps", string.Join(", ", rows), allHit);
        }
    }
}
