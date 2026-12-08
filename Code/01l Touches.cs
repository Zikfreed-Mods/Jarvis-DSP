// Trois touches « Jarvis » en bas de la page des touches du jeu : parler (maintenir), marche, arrêt.
// Le jeu les affiche et les enregistre lui-même avec les siennes ; sans le mod, il les ignore.
// Un appui prévient JarvisVoix par un petit message local (127.0.0.1). Rien d'autre dans le jeu n'est modifié.
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using HarmonyLib;

namespace JarvisDSP
{
    static class TouchesJarvis
    {
        const int PortVoix = 8771;
        const int Parler = 250, Marche = 251, Arret = 252; // le jeu réserve 256 places et s'arrête vers 110
        const int SourisPrecedent = 326, SourisSuivant = 327;
        // Clavier et souris permis. Aucun groupe de conflit : ces touches ne peuvent jamais effacer un réglage du joueur.
        const int Groupe = 2048 | 4096;
        static UdpClient envoi;
        static bool parle;

        // Modificateur 8 = la touche marche aussi avec Maj ou Ctrl enfoncé (en plein vol).
        // Marche et arrêt sur la même touche = un appui allume, le suivant éteint.
        static readonly BuiltinKey[] touches =
        {
            new BuiltinKey("JarvisParler", Parler, SourisPrecedent, 8, ECombineKeyAction.OnceClick, false, true, Groupe),
            new BuiltinKey("JarvisMarche", Marche, SourisSuivant, 8, ECombineKeyAction.OnceClick, false, true, Groupe),
            new BuiltinKey("JarvisArret", Arret, SourisSuivant, 8, ECombineKeyAction.OnceClick, false, true, Groupe)
        };

        public static string Nom(BuiltinKey k)
        {
            return k.id == Parler ? Rapport.T("Jarvis : parler (maintenir)") : k.id == Marche ? Rapport.T("Jarvis : marche") : k.id == Arret ? Rapport.T("Jarvis : arrêt") : ("KEY" + k.name).Translate().Trim();
        }

        public static void Installer()
        {
            Harmony.CreateAndPatchAll(typeof(TouchesJarvis), "zikfreed.dsp.jarvis");
            Ajouter(); // si le jeu était déjà prêt
        }

        // Juste avant que le jeu lise ses touches puis les options enregistrées.
        [HarmonyPrefix, HarmonyPatch(typeof(DSPGame), "InitBuiltinKeyStringTokens")]
        static void Ajouter()
        {
            KeyConfig c = DSPGame.key;
            if (c != null && !c.builtinKeys.Any(k => k.id >= Parler && k.id <= Arret)) c.builtinKeys = c.builtinKeys.Concat(touches).ToArray();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(UIKeyEntry), "SetEntry")]
        static void NommerCreation(UIKeyEntry __instance, BuiltinKey ___builtinKey) { Nommer(__instance, ___builtinKey); }

        [HarmonyPostfix, HarmonyPatch(typeof(UIKeyEntry), "RefreshTranslate")]
        static void NommerLangue(UIKeyEntry __instance, BuiltinKey ___builtinKey) { Nommer(__instance, ___builtinKey); }

        static void Nommer(UIKeyEntry ligne, BuiltinKey k)
        {
            if (k.id < Parler || k.id > Arret) return;
            ligne.functionText.text = Nom(k);
            ligne.functionText.color = Orange; // comme le titre de l'onglet Jarvis : ce qui vient de Jarvis est orange
        }

        public static readonly UnityEngine.Color Orange = new UnityEngine.Color(1f, 0.62f, 0.2f);

        // Pour l'onglet Jarvis des options : nom et touche réglée (0 parler, 1 marche, 2 arrêt).
        public static string NomTouche(int i) { return Nom(touches[i]); }
        public static string TexteTouche(int i) { CombineKey k = Reglee(i); return k.IsNull() ? "—" : k.ToString(); }

        static CombineKey Reglee(int i)
        {
            CombineKey[] perso = VFInput.override_keys;
            return perso != null && !perso[touches[i].id].IsNull() ? perso[touches[i].id] : touches[i].key;
        }

        // Pendant qu'on écrit un texte dans le jeu, une touche du clavier reste une lettre.
        static bool Ignoree(CombineKey k) { return VFInput.inputing && k.keyCode < 323; }

        // Appelé à chaque image.
        public static void Suivre()
        {
            CombineKey p = Reglee(0), m = Reglee(1), a = Reglee(2);
            bool tenue = UnityEngine.Application.isFocused && p.GetKey() && (parle || !Ignoree(p));
            if (tenue != parle) { parle = tenue; Dire(parle ? "parle" : "fini"); }
            bool marche = m.GetKeyDown() && !Ignoree(m), arret = a.GetKeyDown() && !Ignoree(a);
            if (marche || arret) Dire(marche && arret ? "bascule" : marche ? "marche" : "arret");
        }

        public static void Dire(string ordre)
        {
            if (envoi == null) envoi = new UdpClient(AddressFamily.InterNetwork);
            byte[] b = Encoding.ASCII.GetBytes(ordre);
            try { envoi.Send(b, b.Length, new IPEndPoint(IPAddress.Loopback, PortVoix)); }
            catch (SocketException) { } // la voix n'est pas lancée
        }
    }
}
