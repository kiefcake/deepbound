using Deepbound.Core;
using Deepbound.Player;
using Deepbound.Progression;
using Deepbound.UI;
using Deepbound.World;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private static void CheckMinimapZoom()
        {
            int before = Settings.MinimapZoom;
            bool closer = true, saved = true;
            string spans = "";
            float last = float.MaxValue;
            try
            {
                for (int i = 0; i < Settings.MinimapZoomNames.Length; i++)
                {
                    Settings.MinimapZoom = i;
                    if (Minimap.SmallSpan >= last) closer = false;
                    if (i != before && (int)Prefs.GetFloat(Settings.MinimapZoomKey, -1f) != i) saved = false;
                    last = Minimap.SmallSpan;
                    spans += Settings.MinimapZoomNames[i] + " " + last.ToString("F0") + " m  ";
                }
            }
            finally { Settings.MinimapZoom = before; }
            Log("minimap zoom", spans + "each closer " + closer + ", saved " + saved, closer && saved);
        }

        private static void CheckClassFromBrann(NetworkPlayer local)
        {
            const string ask = "Train me as another class.";
            bool allowed = local.GetComponent<PlayerProgress>().CanChangeClass;
            var select = local.GetComponent<CharacterSelect>();
            select.Close();
            Dialogue.DebugBegin(FolkId.Brann);
            int at = Dialogue.DebugOptions().IndexOf(ask);
            bool offered = at >= 0;
            Dialogue.DebugChoose(at);
            bool opened = CharacterSelect.Open;
            select.Close();
            Dialogue.DebugClose();
            Dialogue.DebugBegin(FolkId.Hobb);
            bool onlyBrann = !Dialogue.DebugOptions().Contains(ask);
            Dialogue.DebugClose();
            Log("class from brann", "change allowed " + allowed + ", offered " + offered + ", class screen opened " + opened + ", only Brann " + onlyBrann, offered == allowed && opened == allowed && onlyBrann);
        }
    }
}
