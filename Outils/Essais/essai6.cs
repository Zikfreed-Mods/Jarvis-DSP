using System; using System.Text; using System.Diagnostics;
namespace JarvisDSP { static class Essai6 {
 static Astre A(int g,int id,double x,double y,double r,string n){ var a=new Astre(); a.Genre=g;a.Id=id;a.X=x;a.Y=y;a.Rayon=r;a.Nom=n;a.Vivante=true; return a; }
 static EtatVol B(double vmax){ var e=new EtatVol(); e.EnVol=true; e.VMaxVoile=2000; e.Vitesse=1500; e.VDistorsion=vmax; e.Capacite=800e6; e.Energie=800e6; e.Recharge=2e6; e.ConsoDistorsion=20e6; e.CoutDepart=100e6; e.CoutVitesse=100e3; e.DistorsionPossible=true; e.Distorseurs=5; e.VX=1; return e; }
 static void Vol(string titre, EtatVol e, double v0){
  Console.WriteLine("--- "+titre); Console.WriteLine("    "+Copilote.Phrase(e)); double t=0; bool w=false; double reg=0;
  Action<int,string,string> dire=(c,l,d)=>{ Console.WriteLine("{0,6:0.0}s  {1} {2} {3}",t,c,l,d); if(c==117) w=true; };
  for(;t<1500;t+=0.05){ if(Math.Abs(t-2)<0.01) w=true; e.Temps=t; e.Distorsion=w; e.EtatDistorsion=reg;
   double fr=0; bool sys=false; foreach(var a in e.Astres){ double d=Math.Sqrt(a.X*a.X+a.Y*a.Y), face=a.X/d; if(a.Genre==0){ sys=d<1.8e6; if(sys) fr=Math.Max(fr,Math.Pow(Math.Max(0,Math.Min(1,1-(d-80000)/2400000)),2)*0.36*Math.Max(0,Math.Min(1,face+.7))); } else if(sys&&a.Genre==1) fr=Math.Max(fr,Math.Pow(Math.Max(0,Math.Min(1,1-(d-a.Rayon-3000)/160000)),2.5)*0.68); else if(sys) fr=Math.Max(fr,Math.Pow(Math.Max(0,Math.Min(1,1-(d-7500)/40000)),2.5)*0.68*Math.Max(0,Math.Min(1,face+.5))); }
   double v=e.VDistorsion*(Math.Pow(1001,reg*(1-fr))-1)/1000; e.Approche=v+e.Vitesse; double pas=e.Approche*0.05;
   e.CX-=pas; foreach(var a in e.Astres) a.X-=pas; e.Distance=Math.Max(0,e.CX-e.CibleRayon); e.MemeSysteme=sys&&e.Astres[e.Astres.Count-1].Genre>=0&&e.CX<1.8e6;
   if(w){ reg=Math.Min(1,reg+0.0167); e.Energie-=(e.ConsoDistorsion*reg*(1-fr)-e.Recharge)*0.05; if(e.Energie<=0){e.Energie=0;w=false;} if(e.CibleGenre==1&&e.CX<e.CibleRayon+Math.Min(500+.1*v,4000)){ Console.WriteLine("{0,6:0.0}s  (sortie auto du jeu)",t); w=false; Copilote.Suivre(e,dire); break; } if(e.CibleGenre==0&&e.CX<80000){ Console.WriteLine("{0,6:0.0}s  (a 2 UA de l etoile)",t); break; } }
   else { reg=Math.Max(0,reg-.2); e.Energie=Math.Min(e.Capacite,e.Energie+e.Recharge*.05); }
   if(((int)Math.Round(t/0.05))%5==0){ e.Distorsion=w; Copilote.Suivre(e,dire); } }
  var z=B(1); z.EnVol=false; Copilote.Suivre(z,dire); }
 static void Main(){ Console.OutputEncoding=new UTF8Encoding(false);
  var e=B(2400000); e.Cible="Terre"; e.CibleId=201; e.CibleGenre=1; e.CibleRayon=200; e.CX=8*Copilote.AL; e.Distance=e.CX-200; e.Astres.Add(A(0,200,e.CX+30000,20000,0,"")); e.Astres.Add(A(1,201,e.CX,0,200,"")); Vol("planete a 8 AL",e,0);
  e=B(2400000); e.Cible="Dyson 1"; e.CibleId=300; e.CibleGenre=0; e.CX=30*Copilote.AL; e.Distance=e.CX; e.Astres.Add(A(0,300,e.CX,0,0,"")); e.Astres.Add(A(2,1000001,e.CX-150000,15000,0,"la ruche alpha")); Vol("etoile a 30 AL, ruche sur la route",e,0);
  e=B(1200000); e.Cible="Loin"; e.CibleId=400; e.CibleGenre=0; e.CX=60*Copilote.AL; e.Distance=e.CX; e.Recharge=8e6; e.Astres.Add(A(0,400,e.CX,0,0,"")); Vol("60 AL avec arrets",e,0);
  e=B(2400000); e.Cible="Roket"; e.CibleId=201; e.CibleGenre=1; e.CibleRayon=200; e.CX=2*Copilote.UA; e.Systeme="S"; e.MemeSysteme=true; e.Distance=e.CX-200; e.Astres.Add(A(0,200,e.CX/2,60000,0,"")); e.Astres.Add(A(1,201,e.CX,0,200,"")); Vol("meme systeme 2 UA",e,0);
  e=B(2400000); e.Cible="Loin"; e.CibleId=201; e.CibleGenre=1; e.CibleRayon=200; e.CX=20*Copilote.UA; e.Systeme="S"; e.MemeSysteme=true; e.Distance=e.CX-200; e.Astres.Add(A(0,200,e.CX/2,60000,0,"")); e.Astres.Add(A(1,201,e.CX,0,200,"")); Vol("meme systeme 20 UA",e,0);
  e=B(2400000); e.Cible="X"; e.CibleGenre=0; e.CX=200000; e.Distorsion=true; for(int i=0;i<9;i++) e.Astres.Add(A(i==0?0:1,i,200000+i*1000,9000*i,200,"")); double en; var sw=Stopwatch.StartNew(); for(int i=0;i<200;i++) Copilote.Simuler(e,out en); Console.WriteLine("cout d un calcul : "+(sw.Elapsed.TotalMilliseconds/200).ToString("0.00")+" ms");
 }}}
