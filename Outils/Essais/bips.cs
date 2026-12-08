using System; using JarvisDSP;
static class P {
 const double UA=40000, AL=2400000;
 static double hor=1000, lat=200; static void Cas(string nom, double dist, double vd, double erreur, bool recul, int ups){
  double s=0,regime=0,regl=1,warp=1,voile=1500; bool cmd=true; Console.Write(nom+" : ");
  double presse=-1, t0=(hor+=2000); int n; { EtatVol z=new EtatVol(); z.Temps=t0-100; Copilote.Suivre(z,(c,l,d)=>{}); } double fin=0;
  for(n=0;n<60000;n++){ double t=t0+n/60.0;
   if(n%15==0){ EtatVol e=new EtatVol(); e.Temps=t; e.EnVol=true; e.Distorsion=cmd||regime>0; e.Cible="la graine"; e.CibleId=-5; e.CibleGenre=3; e.CX=dist-s; e.CY=lat; e.Distance=Math.Sqrt((dist-s)*(dist-s)+lat*lat); e.VX=1; e.VDistorsion=vd; e.Vitesse=voile; e.VMaxVoile=2000; e.Reglage=regl; e.EtatDistorsion=regime; e.Energie=1e12; e.Capacite=1e12; e.Approche=dist>s?voile:-voile; e.MemeSysteme=dist-s<40*UA; e.DistorsionPossible=true; e.Distorseurs=9;
    Copilote.Suivre(e,(c,l,d)=>Console.Write("["+c+" "+d+" à "+Math.Round(t-t0,1)+"] ")); }
   int b=Copilote.Bip(t); if(b>0) Console.Write((b==1?"bip ":"COUPE ")+Math.Round(t-t0,2)+" ");
   if(b==2) presse=t+0.08+erreur;           // 0,08 = retard du son
   if(presse>0&&t>=presse&&cmd){cmd=false;}
   if(recul&&cmd&&dist-s<vd*1.5) regl=Math.Max(0.2,regl-0.008);
   regime=cmd?Math.Min(1,regime+0.005565556):Math.Max(0,regime-0.06667667);
   s+=(vd*(Math.Pow(1001,regime*regl)-1)/1000+voile)/60;
   if(!cmd&&regime<=0){break;} }
  Console.WriteLine("=> "+Math.Round((dist-s)/UA,2)+" UA "+(dist>s?"avant":"APRÈS")+", "+Math.Round((n)/60.0,1)+" s");
 }
 static void Main(){ Cas("ton vol, 18 AL, pile",18*AL,15.07*UA,0,false,60); lat=8.5*UA; Cas("mal vise, passe a 8,5 UA",18*AL,15.07*UA,0.05,false,60); lat=200; foreach(double al in new[]{0.4,1.0}){ double vd=al*AL; Console.WriteLine("--- vitesse max "+al+" AL/s");
  Cas("3 AL, pile",3*AL,vd,0,false,60); Cas("3 AL, +0,1 s",3*AL,vd,0.1,false,60); Cas("3 AL, -0,1 s",3*AL,vd,-0.1,false,60);
  Cas("12 AL, +0,05",12*AL,vd,0.05,false,60); Cas("20 UA",20*UA,vd,0.05,false,60); Cas("5 UA",5*UA,vd,0.05,false,60); Cas("1 UA",1*UA,vd,0.05,false,60);
  Cas("12 AL, recul tenu",12*AL,vd,0.1,true,60);} } }
