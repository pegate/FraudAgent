"""Generate the self-contained offline presentation from exported study data."""
import json
import argparse
import os
import shutil
import subprocess
import tempfile
from html import escape
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def read(*parts):
    return json.loads(ROOT.joinpath(*parts).read_bytes())


def table(headings, rows):
    cells = lambda tag, values: "".join(f"<{tag}>{escape(str(v))}</{tag}>" for v in values)
    return ("<table><thead><tr>" + cells("th", headings) + "</tr></thead><tbody>" +
            "".join("<tr>" + cells("td", row) + "</tr>" for row in rows) + "</tbody></table>")


def fraction(m):
    return f"{m['n']}/{m['d']}" if m["d"] else "undefined"


def build():
    summary=read("reports","confirmation","summary.json")
    pilot=read("reports","pilot","cases.json")
    historic=read("reports","historical","summary.json")["conditions"]["P0 r1"]
    plan=read("research","frozen","confirmation.json")
    first=read("research","frozen","pilot.json")["cases"][0]
    replay=[r for r in pilot if r["id"]==first]
    reference=next(r for r in replay if r["condition"]=="P2")
    receipts={v["tool"]:v["value"] for v in reference["evidence"]}
    history=receipts["GetCardStatistics"]
    context=receipts["GetCountryRisk"]
    inputs=read("research","datasets","development.json")
    tx=next(t for t in inputs if t["id"]==first)
    sections=[]
    def slide(title, content):
        sections.append("<section><h1>"+escape(title)+"</h1>"+content+"</section>")

    slide("Prompt-engineered fraud investigation",
          '<p class="lead">How does the same analyst model decide when only its instructions change?</p>'
          '<p>Suspicious synthetic card transactions · SE421 Prompt Engineering</p>'
          '<p>Üsküdar University · Samed Gökçenay, Mehmet Ali Onay and Yasin Çınar</p>')
    slide("Three ways to ask for the same decision",
          table(["Condition","Instruction"],[
               ["P2 · Structured zero-shot","Compare current behavior with earlier card evidence."],
               ["P3 · Few-shot","Use the same core plus three fictional worked examples."],
               ["P4 · Systematic assessment","Use the same core plus a private evidence-checking instruction."]])+
          f"<p>{len(plan['cases'])} held-out cases · {plan['design']['repetitions']} repetitions · seven conditions in total.</p>"
          "<p>All conditions share the model, three tools, evidence availability, temperature and final JSON schema.</p>")
    slide("A replayed development case",
          f"<p class='lead'>{tx['amount']:,.2f} TL · {escape(tx['country'])} · {escape(tx['merchantCategory'])}</p>"
          f"<p>Statistics show {history['transactionCount']} prior transactions and a {history['maxAmount']:,.2f} TL maximum. "
          f"The risk tool returned {escape(context['risk'])} risk. Previous use of this country: {str(context['usedByCardBefore']).lower()}.</p>"+
          table(["Prompt","Saved verdict"],[(r["condition"],r["verdict"]) for r in replay])+
          "<p>The scorer labelled this case "+escape(reference["truth"])+". Only the scorer received that label.</p>")
    rows=[]
    for key,s in summary["conditions"].items():
        if key.split()[0] in ("P2","P3","P4"):
            m=s["metrics"]
            rows.append([key,fraction(m["selective_accuracy"]),fraction(m["coverage"]),
                         fraction(m["fraud_detection"]),fraction(m["uncertain_rate"])])
    slide("Held-out comparison",
          "<p>"+escape(summary["status"])+f" · {summary['attempted']}/{summary['expected']} case-runs attempted.</p>"+
          table(["Condition","Correct / decided","Decided / attempted","Rejected / all fraud","Uncertain / valid"],rows)+
          "<p>Each fraction retains its own denominator. Repetitions revisit the same transactions.</p>")
    agreement=[(k,fraction(v["agreement"]),v["cards"]) for k,v in summary["paired"].items()
               if " vs " in k and k.split()[0] in ("P2","P3","P4")]
    slide("How repeatable were the verdicts?",
          table(["Conditions compared","Equal verdicts / valid pairs","Distinct cards"],agreement)+
          "<p>Agreement includes Uncertain. Card-level resampling keeps repeated transactions from the same card together.</p>"
          "<p>As historical context, SE423 made "+fraction(historic["metrics"]["coverage"])+
          " firm decisions and detected "+fraction(historic["metrics"]["fraud_detection"])+" actual frauds. That archive used a different population.</p>")
    slide("What the evidence supports",
          "<p class='lead'>Schema validity checks the answer's form. Grounding requires checking its claims.</p>"
          "<p>Compare each explanation with the actual tool receipts. A derived ratio can be correct even when its number does not appear verbatim in a receipt.</p>"
          "<p>The human grounding worksheet is pending. The synthetic country table, small matched sample and single hosted model limit generalization.</p>")
    page="""<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>SE421 · Prompt-engineered fraud investigation</title>
<style>
*{box-sizing:border-box} body{background:#eff3f3;color:#172f37;margin:0;font:clamp(16px,2vw,25px)/1.5 'Source Sans 3',Segoe UI,sans-serif}
main{max-width:1160px;margin:auto;padding:4vh 4vw 12vh}section{background:white;padding:clamp(24px,5vw,72px);min-height:73vh;border-top:7px solid #26636b}
h1{font:600 clamp(32px,4.6vw,66px)/1.06 Georgia,serif;margin:0 0 .6em;letter-spacing:-.025em}
p{max-width:58em}.lead{font-size:1.4em;color:#23565e}table{width:100%;border-collapse:collapse;text-align:left;font-size:.88em}
td,th{padding:.42em .6em;border-bottom:1px solid #cdd8d9}th{background:#e7eff0}nav{position:fixed;bottom:0;left:0;right:0;background:#eff3f3;display:flex;justify-content:center;align-items:center;gap:1em;padding:.55em}
button{font:inherit;font-size:.83em;color:#fff;background:#245961;border:0;border-radius:4px;padding:.35em .9em;cursor:pointer}button:disabled{opacity:.45}
@page{size:13.333in 7.5in;margin:.42in}
@media print{body{background:white;font-size:15pt}main{padding:0;max-width:none}section,section[hidden]{display:block;break-after:page;min-height:0;padding:20pt}section:last-child{break-after:auto}h1{font-size:34pt}nav{display:none}}
</style><main>"""+"".join(sections)+"""</main><nav aria-label="Slides"><button id="previous">Previous</button>
<span id="position" aria-live="polite"></span><button id="next">Next</button></nav>
<script>
const slides=[...document.querySelectorAll('section')],prev=document.querySelector('#previous'),next=document.querySelector('#next');
let index=0;
function show(i){index=Math.max(0,Math.min(i,slides.length-1));slides.forEach((s,j)=>s.hidden=(j!==index));
document.querySelector('#position').textContent=(index+1)+' / '+slides.length;prev.disabled=index===0;next.disabled=index===slides.length-1;}
prev.onclick=()=>show(index-1);next.onclick=()=>show(index+1);
document.addEventListener('keydown',e=>{if(e.key==='ArrowRight')show(index+1);if(e.key==='ArrowLeft')show(index-1)});
show(0);
</script></html>"""
    path=ROOT/"reports"/"presentation.html"
    path.write_text(page,encoding="utf-8")
    print(path)
    return path


def print_pdf(path):
    candidates = [shutil.which("chromium"), shutil.which("google-chrome"),
                  Path(os.environ.get("ProgramFiles", ""))/"Google/Chrome/Application/chrome.exe",
                  Path(os.environ.get("ProgramFiles(x86)", ""))/"Microsoft/Edge/Application/msedge.exe"]
    browser = next((p for p in candidates if p and Path(p).is_file()),None)
    if browser is None:
        raise ValueError("Open the HTML in a browser and print to PDF, or install Chromium.")
    scratch=ROOT/"tests/obj"
    scratch.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=scratch,ignore_cleanup_errors=True) as profile:
        subprocess.run([str(browser),"--headless","--no-first-run","--disable-sync","--disable-background-networking",
                        "--proxy-server=127.0.0.1:1",f"--user-data-dir={profile}",
                        "--no-pdf-header-footer",f"--print-to-pdf={path.with_suffix('.pdf')}",path.as_uri()],
                       check=True,timeout=60,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    print(path.with_suffix(".pdf"))


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pdf",action="store_true",help="also print using a local Chromium browser")
    args=parser.parse_args()
    output=build()
    if args.pdf:
        print_pdf(output)
