// Masquer les alertes d'un objet (Zikfreed, 9/12 : « avec 3 millions de fantômes, on ne voit plus rien ») : dans la liste des
// alertes du jeu (la roue en haut de l'écran), un clic DROIT sur un objet (ex. panneau solaire) cache à l'écran les icônes
// « objet manquant » de ses fantômes ; l'icône de la liste s'estompe ; un 2e clic droit les remet. Le clic gauche reste celui
// du jeu (suivre un fantôme). Seulement l'affichage : les compteurs, la liste et les drones ne changent pas.
// Comment : le jeu envoie toute la liste des alertes à la carte graphique dans WarningSystem.DrawFocusDetail, qui saute
// celles dont state vaut 0. On les éteint juste avant, on les rallume juste après. Alerte « objet manquant » = signal 405 (et 406 = objets au sol),
// detailId1 = l'objet (WarningSystem.WarningLogic).
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace JarvisDSP
{
    static class AlertesMasquees
    {
        const int SignalObjetManquant = 405, SignalDechet = 406; // 406 = objets au sol (TrashSystem.GameTick ; bug vu par Zikfreed le 10/12 : 59 pierres restaient visibles)
        static readonly HashSet<int> masques = new HashSet<int>();
        static readonly List<int> eteintes = new List<int>(), etats = new List<int>();
        static object partie;
        static readonly System.Reflection.FieldInfo champObjets = AccessTools.Field(typeof(UIWarningWindow), "itemEntries");
        static List<UIWarningItemEntry> objetsDe(UIWarningWindow w) { return champObjets == null ? null : champObjets.GetValue(w) as List<UIWarningItemEntry>; }
        static readonly BepInEx.Logging.ManualLogSource journal = BepInEx.Logging.Logger.CreateLogSource("Jarvis alertes");

        internal static void Installer() { Harmony.CreateAndPatchAll(typeof(AlertesMasquees), "zikfreed.dsp.jarvis.alertes"); }

        [HarmonyPrefix, HarmonyPatch(typeof(WarningSystem), "DrawFocusDetail")]
        static void AvantDessin(WarningSystem __instance)
        {
            eteintes.Clear(); etats.Clear();
            if (!ReferenceEquals(partie, __instance.gameData)) { partie = __instance.gameData; masques.Clear(); } // autre partie : tout revient
            if (masques.Count == 0 || __instance.warningPool == null) return;
            WarningData[] w = __instance.warningPool;
            for (int i = 1; i < __instance.warningCursor; i++)
                if (w[i].id == i && w[i].state > 0 && (w[i].signalId == SignalObjetManquant || w[i].signalId == SignalDechet) && masques.Contains(w[i].detailId1))
                {
                    eteintes.Add(i); etats.Add(w[i].state);
                    w[i].state = 0;
                }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(WarningSystem), "DrawFocusDetail")]
        static void ApresDessin(WarningSystem __instance)
        {
            WarningData[] w = __instance.warningPool;
            for (int k = 0; k < eteintes.Count; k++)
                if (w != null && eteintes[k] < w.Length) w[eteintes[k]].state = etats[k];
            eteintes.Clear(); etats.Clear();
        }

        // Clic droit sur un objet de la liste des alertes : branché une fois par case, au premier affichage (Refresh),
        // le jeu y met déjà RemoveTargetWarningData (sans effet sur l'alerte « objet manquant »).
        static readonly HashSet<UIWarningItemEntry> branchees = new HashSet<UIWarningItemEntry>();

        static void Brancher(UIWarningItemEntry e)
        {
            if (e.button == null || branchees.Contains(e)) return;
            if (branchees.Count == 0) journal.LogInfo("Alertes : liste des objets affichée, clic droit branché");
            branchees.Add(e);
            e.button.onRightClick += delegate(int x)
            {
                if (e.detailId1 <= 0) return;
                bool cache = !masques.Remove(e.detailId1);
                if (cache) masques.Add(e.detailId1);
                journal.LogInfo("Alertes : objet " + e.detailId1 + (cache ? " masqué" : " remis"));
                Estomper(e);
            };
        }

        [HarmonyPostfix, HarmonyPatch(typeof(UIWarningItemEntry), "Refresh")]
        static void ApresRefresh(UIWarningItemEntry __instance) { Brancher(__instance); Estomper(__instance); }

        // Les clics n'arrivent pas aux boutons des objets (essai du 9/12) : on lit la souris à chaque image, fenêtre ouverte.
        // Donc : clic GAUCHE dans la fenêtre, sur l'icône d'un objet (Zikfreed : « un clic gauche serait plus logique »).
        [HarmonyPostfix, HarmonyPatch(typeof(UIWarningWindow), "_OnUpdate")]
        static void ClicFenetre(UIWarningWindow __instance)
        {
            if (!Input.GetMouseButtonDown(0) || objetsDe(__instance) == null) return;
            foreach (UIWarningItemEntry e in objetsDe(__instance))
            {
                if (e == null || !e.gameObject.activeInHierarchy || e.detailId1 <= 0 || e.rectTrans == null) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(e.rectTrans, Input.mousePosition, __instance.uiCam)) continue;
                bool cache = !masques.Remove(e.detailId1);
                if (cache) masques.Add(e.detailId1);
                journal.LogInfo("Alertes : objet " + e.detailId1 + (cache ? " masqué" : " remis") + " (clic gauche)");
                Estomper(e);
                return;
            }
        }

        static void Estomper(UIWarningItemEntry e)
        {
            if (e.iconImage1 == null) return;
            Color c = e.iconImage1.color;
            c.a = masques.Contains(e.detailId1) ? 0.25f : 1f;
            e.iconImage1.color = c;
        }
    }
}
