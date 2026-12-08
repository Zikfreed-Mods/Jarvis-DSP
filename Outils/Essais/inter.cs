using System;
namespace Essai {
    class Interception
    {
        public const double Portee = 3000;
        bool approche, portee;
        double derniere = -100, fuite = -1, fuiteDite = -100;

        // distance en mètres ; vitesse = vitesse de rapprochement (négative quand on s'éloigne) ;
        // devant = 1 si on vole droit vers elle, -1 si elle est dans notre dos.
        public void Suivre(double temps, double distance, double vitesse, double devant, bool distorsion, Action<int, string, string> dire)
        {
            if (temps < derniere) derniere = -100;
            if (temps < fuiteDite) fuiteDite = -100;
            if (vitesse > 100) approche = true;
            if (distance > 3 * Portee) portee = false;
            if (distorsion) return;
            if (!portee && distance < Portee) { portee = true; approche = false; derniere = temps; dire(161, "", ""); return; }
            // Elle avance elle aussi : s'éloigner ne veut pas dire dépassée, il faut qu'elle soit derrière nous.
            if (vitesse > -50 || devant < 0.5 || distance < Portee) fuite = -1;
            else if (fuite < 0 || temps < fuite) fuite = temps;
            else if (temps - fuite > 4 && temps - fuiteDite > 25) { fuiteDite = temps; dire(171, "", ""); }
            // Pas plus d'une fois toutes les 10 secondes.
            if (approche && vitesse < -50 && devant < -0.2 && distance > Portee && temps - derniere > 10) { approche = false; derniere = temps; dire(162, "", ""); }
        }
    }

 public static class P {
  static void Cas(string nom, double d0, double vit, double duree, Func<double,double> devant, Func<double,double> v, Func<double,bool> warp) {
   Interception x = new Interception(); double d = d0; Console.Write(nom + " : ");
   for (double t = 100; t < 100 + duree; t += 0.25) { double vv = v(t-100); d = Math.Abs(d - vv * 0.25); x.Suivre(t, d, vv, devant(t-100), warp(t-100), (c,a,b) => Console.Write("[" + c + " à " + (t-100) + " s] ")); }
   Console.WriteLine(); }
  public static void Main() {
   Cas("sortie de distorsion, elle file devant (ton cas)", 5e6, 0, 60, t => 0.98, t => t < 5 ? 500000 : -700, t => t < 5);
   Cas("sortie puis on reprend de la vitesse en 3 s", 5e6, 0, 60, t => 0.98, t => t < 5 ? 500000 : t < 8 ? -700 : 900, t => t < 5);
   Cas("vraiment dépassée", 5e5, 0, 40, t => t < 5 ? 0.98 : -0.95, t => t < 5 ? 90000 : -1500, t => t < 4);
   Cas("arrivée normale à portée", 20000, 0, 60, t => 0.99, t => 600, t => false);
  } } }