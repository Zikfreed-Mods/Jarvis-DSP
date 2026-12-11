// « Reprendre la dernière partie » : quelle sauvegarde charger. Le bouton « Continuer » du jeu ne prend que _lastexit_, écrit
// seulement quand on QUITTE normalement ; après une sauvegarde manuelle puis une fermeture brutale, il reprenait un vieil état
// (Zikfreed, 10/12). Jarvis retient donc la dernière partie chargée ou sauvegardée (manuelle, auto ou _lastexit_).
using System;
using System.IO;
using HarmonyLib;

namespace JarvisDSP
{
    static class DernierePartie
    {
        internal static void Installer() { Harmony.CreateAndPatchAll(typeof(DernierePartie), "zikfreed.dsp.jarvis.reprendre"); }

        static string Fichier()
        {
            return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP"), "Derniere partie.txt");
        }

        static void Retenir(string nom)
        {
            try
            {
                if (string.IsNullOrEmpty(nom)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(Fichier()));
                File.WriteAllText(Fichier(), nom);
            }
            catch (Exception) { }
        }

        // Nom de la sauvegarde à reprendre, si elle existe encore ; sinon null (le bouton du jeu fera son travail).
        internal static string Lire()
        {
            try
            {
                if (!File.Exists(Fichier())) return null;
                string nom = File.ReadAllText(Fichier()).Trim();
                return nom != "" && GameSave.SaveExist(nom) ? nom : null;
            }
            catch (Exception) { return null; }
        }

        // Le bouton « Continuer » du jeu aussi (Zikfreed, 10/12 : il a cliqué dessus et a repris l'ancien état). Même geste que le
        // bouton (UIMainMenu.OnContinueButtonClick), avec le nom retenu ; si c'est _lastexit_, le bouton fait son travail normal.
        [HarmonyPrefix, HarmonyPatch(typeof(UIMainMenu), "OnContinueButtonClick")]
        static bool Continuer(UIMainMenu __instance)
        {
            try
            {
                Traverse verrou = Traverse.Create(__instance).Field("locked");
                if (verrou.GetValue<bool>()) return true;
                string nom = Lire();
                if (nom == null || nom == GameSave.LastExit) return true;
                GameDesc desc = GameSave.LoadGameDesc(nom);
                if (desc == null) return true;
                UnityEngine.Debug.Log("Jarvis, reprendre : « Continuer » charge « " + nom + " »");
                DSPGame.StartGame(nom);
                DSPGame.WillEnableSandboxTools = desc.isSandboxMode;
                DSPGame.LoadWithGoalLevel = desc.goalLevel;
                verrou.SetValue(true);
                DSPGame.RecordPlayVersion();
                return false;
            }
            catch (Exception) { return true; }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameSave), "SaveCurrentGame")]
        static void Sauvee(string saveName, bool __result) { if (__result) Retenir(saveName); }

        [HarmonyPostfix, HarmonyPatch(typeof(GameSave), "SaveAsLastExit")]
        static void Quittee() { Retenir(GameSave.LastExit); }

        [HarmonyPostfix, HarmonyPatch(typeof(DSPGame), "StartGame", new Type[] { typeof(string) })]
        static void Chargee(string _loadFile) { Retenir(_loadFile); }
    }
}
