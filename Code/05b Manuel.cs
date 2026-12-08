// Manuel des commandes : une page HTML locale, refaite à chaque lancement depuis les fichiers « Langues/<langue>/Phrases.txt ».
// Un fichier par langue : chacun devient un choix dans la liste des langues de la page. Aucune connexion, aucun fichier extérieur.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

static class Manuel
{
    static string Fichier { get { return Path.Combine(JarvisVoix.Donnees, "11 Manuel.html"); } }
    static string H(string s) { return WebUtility.HtmlEncode(s); }

    public static void Ouvrir()
    {
        try { Ecrire(); Process.Start(Fichier); }
        catch (Exception e) { JarvisVoix.Journal("Manuel : " + e.Message); }
    }

    public static void Ecrire()
    {
        StringBuilder pages = new StringBuilder(), langues = new StringBuilder();
        foreach (Phrases p in Phrases.Toutes())
        {
            langues.Append("<option value=").Append(H(p.Code)).Append('>').Append(H(p.Nom)).Append("</option>");
            Page(pages, p, p.Code);
        }
        File.WriteAllText(Fichier, Modele.Replace("@defaut", Reglages.Langue).Replace("@nom", H(Reglages.Nom)).Replace("@langues", langues.ToString()).Replace("@pages", pages.ToString()), new UTF8Encoding(true));
    }

    static void Page(StringBuilder b, Phrases p, string code)
    {
        Func<string, string> t = k => { string v; return H((p.Textes.TryGetValue(k, out v) ? v : k).Replace("{nom}", Reglages.Nom)); };
        b.Append("<section lang=").Append(code).Append(" data-chercher='").Append(t("manuel_chercher")).Append("' data-deplier='").Append(t("manuel_deplier")).Append("' data-replier='").Append(t("manuel_replier"))
         .Append("' data-petit='").Append(t("manuel_petit")).Append("' data-grand='").Append(t("manuel_grand")).Append("' data-langue='").Append(t("manuel_langue")).Append("' data-titre='").Append(t("manuel_titre")).Append("'>\n<p>").Append(t("manuel_aide")).Append("</p>\n");
        HashSet<string> faits = new HashSet<string>();
        bool theme = false, grille = false, colonne = false;
        int n = 0;
        // Une commande ajoutée au 06 mais oubliée dans [manuel] apparaît quand même, dans un dernier bloc.
        HashSet<string> prevues = new HashSet<string>(p.Manuel.Select(x => x.Key));
        List<KeyValuePair<string, string>> plan = new List<KeyValuePair<string, string>>(p.Manuel);
        string[] oubliees = p.Commandes.Keys.Where(k => !prevues.Contains(k)).ToArray();
        if (oubliees.Length > 0) plan.Add(new KeyValuePair<string, string>("theme", t("manuel_autres")));
        plan.AddRange(oubliees.Select(k => new KeyValuePair<string, string>(k, "")));
        foreach (KeyValuePair<string, string> x in plan)
        {
            if (x.Key == "theme")
            {
                if (colonne) b.Append("</details>\n");
                if (theme) b.Append(grille ? "</div></details>\n" : "</details>\n");
                b.Append("<details class=theme id=").Append(code).Append(++n).Append("><summary>").Append(H(x.Value)).Append("</summary>\n");
                theme = true;
                colonne = grille = false;
            }
            // Les remarques d'un bloc viennent avant ses colonnes.
            else if (x.Key == "note") b.Append("<p class=note>").Append(H(x.Value.Replace("{nom}", Reglages.Nom))).Append("</p>\n");
            else if (x.Key == "colonne" || !colonne)
            {
                if (colonne) b.Append("</details>\n");
                if (!grille) b.Append("<div class=colonnes>\n");
                grille = true;
                b.Append("<details class=colonne open id=").Append(code).Append(++n).Append("><summary>").Append(x.Key == "colonne" ? H(x.Value) : "…").Append("</summary>\n");
                colonne = true;
            }
            if (p.Commandes.ContainsKey(x.Key) && faits.Add(x.Key)) Fiche(b, p.Commandes[x.Key], x.Value);
        }
        if (colonne) b.Append("</details>\n");
        if (theme) b.Append(grille ? "</div></details>\n" : "</details>\n");
        b.Append("</section>\n");
    }

    static void Fiche(StringBuilder b, Commande c, string aide)
    {
        // « explication | exemple » : l'exemple complète les commandes qui attendent un nom.
        string[] p = aide.Split('|');
        string suite = c.Chemin.EndsWith("=") ? " <i>" + H(p.Length > 1 ? p[1].Trim() : "…") + "</i>" : "";
        string titre = "<b>" + H(c.Phrases[0]) + suite + "</b>" + (p[0].Trim() == "" ? "" : "<span>" + H(p[0].Trim()) + "</span>");
        if (c.Phrases.Length == 1) b.Append("<div class=c>").Append(titre).Append("</div>\n");
        else b.Append("<details class=c><summary>").Append(titre).Append("</summary><ul>").Append(string.Join("", c.Phrases.Skip(1).Select(x => "<li>" + H(x) + suite + "</li>").ToArray())).Append("</ul></details>\n");
    }

    const string Modele = @"<!DOCTYPE html>
<html lang=@defaut><head><meta charset=utf-8><meta name=viewport content='width=device-width'><title>@nom</title>
<style>
body{margin:0;background:#0e1621;color:#e6edf3;font:16px/1.35 Verdana,Arial,sans-serif}
main{padding:0 14px 30px}
header{position:sticky;top:0;background:#0e1621;padding:8px 14px;border-bottom:1px solid #2b3b4e;z-index:1;display:flex;flex-wrap:wrap;gap:8px;align-items:center}
h1{margin:0 12px 0 0;font-size:1.3em;color:#6fd3ff}
p{margin:8px 0;color:#b4c3d1}
input,button,select{font:inherit;padding:5px 10px;border-radius:7px;border:1px solid #3d5570;background:#182433;color:inherit}
input{flex:0 1 300px;min-width:160px}
#langue{margin-left:auto}
button{cursor:pointer}button:hover{background:#243850}
summary{cursor:pointer}
section[hidden]{display:none}
.theme{margin:8px 0;background:#121d2a;border-radius:10px}
.theme>summary{padding:8px 14px;font-size:1.25em;font-weight:bold;color:#6fd3ff}
.theme>summary:hover{background:#1c2c40;border-radius:10px}
.colonnes{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,15.5em),1fr));gap:10px;padding:0 10px 10px;align-items:start}
.note{margin:0 14px 8px;color:#ffd479}
.colonne{background:#182636;border-radius:8px;overflow:hidden}
.colonne>summary{padding:6px 12px;font-weight:bold;color:#ffd479;background:#20334a}
.c{padding:5px 12px;border-top:1px solid #26384c}
.c>summary{list-style:none}.c>summary::-webkit-details-marker{display:none}
.c>summary:hover b{text-decoration:underline}
.c>summary b::after{content:' +';color:#5f7d9b}.c[open]>summary b::after{content:' \2212'}
.c b{display:block}
.c i{color:#8fe3a8;font-style:normal}
.c span{display:block;color:#a9bac9;font-size:.86em}
.c ul{margin:3px 0;padding-left:20px;color:#cfe3f5;font-size:.92em}
</style></head><body>
<header><h1></h1><input id=q type=search><button id=plus></button><button id=moins></button><button id=petit>A&minus;</button><button id=grand>A+</button><select id=langue>@langues</select></header>
<main>
@pages</main>
<script>
var e=function(i){return document.getElementById(i)},q=e('q'),choix=e('langue'),page,memoire={};
try{memoire=JSON.parse(localStorage.getItem('jarvis-manuel')||'{}')}catch(x){}
function garder(){try{localStorage.setItem('jarvis-manuel',JSON.stringify(memoire))}catch(x){}}
function tous(s,d){return [].slice.call((d||page).querySelectorAll(s))}
function simple(s){return s.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/’/g,""'"")}
var blocs='.theme,.colonne';
function remettre(){tous(blocs).forEach(function(d){d.open=d.id in memoire?memoire[d.id]:d.className==='colonne'});tous('details.c').forEach(function(d){d.open=!!memoire.phrases})}
function langue(l){
 tous('section',document).forEach(function(s){s.hidden=s.lang!==l;if(s.lang===l)page=s});
 document.documentElement.lang=choix.value=l;
 var t=page.dataset;document.title=document.querySelector('h1').textContent=t.titre;
 q.placeholder=t.chercher;q.setAttribute('aria-label',t.chercher);e('plus').textContent=t.deplier;e('moins').textContent=t.replier;
 e('petit').title=t.petit;e('grand').title=t.grand;choix.title=t.langue;choix.setAttribute('aria-label',t.langue);
 remettre();if(q.value)chercher()}
function taille(n){memoire.taille=Math.max(11,Math.min(26,n));document.body.style.fontSize=memoire.taille+'px';garder()}
function chercher(){
 var m=simple(q.value.trim());
 tous('.c').forEach(function(c){c.style.display=simple(c.textContent).indexOf(m)>=0?'':'none'});
 tous(blocs).forEach(function(d){var vu=tous('.c',d).some(function(c){return c.style.display===''});d.style.display=vu?'':'none';if(m)d.open=vu});
 tous('.note').forEach(function(n){n.style.display=m?'none':''});
 if(!m)remettre()}
document.addEventListener('click',function(x){
 var s=x.target.closest&&x.target.closest('summary'),d=s&&s.parentNode;
 if(d&&d.id&&!q.value)setTimeout(function(){memoire[d.id]=d.open;garder()},50)});
function ouvrir(o){tous('.theme').forEach(function(d){d.open=memoire[d.id]=o});if(o)tous('.colonne').forEach(function(d){d.open=memoire[d.id]=true});
 memoire.phrases=o;tous('details.c').forEach(function(d){d.open=o});garder()}
e('plus').onclick=function(){ouvrir(true)};e('moins').onclick=function(){ouvrir(false)};
e('petit').onclick=function(){taille((memoire.taille||16)-1)};e('grand').onclick=function(){taille((memoire.taille||16)+1)};
q.oninput=chercher;choix.onchange=function(){memoire.langue=choix.value;garder();langue(choix.value)};
if(memoire.taille)taille(memoire.taille);
langue(tous('section',document).some(function(s){return s.lang===memoire.langue})?memoire.langue:'@defaut');
</script></body></html>";
}
