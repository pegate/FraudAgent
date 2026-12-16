"""Generate the self-contained offline presentation from exported study data."""
import base64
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
    summary=read("reports","main30","summary.json")
    saved=read("reports",summary["sourceStudy"],"cases.json")
    by_slot={(r["id"],r["condition"],r["rep"]):r for r in saved}
    example_id=next(tx for tx in summary["caseIds"]
                    if by_slot[tx,"M2",1]["verdict"]!=by_slot[tx,"M4",1]["verdict"])
    example=[by_slot[example_id,f"M{i}",1] for i in range(7)]
    reference=by_slot[example_id,"M2",1]
    inputs=read("research","datasets","heldout.json")
    tx=next(t for t in inputs if t["id"]==example_id)
    def graphic(filename, alt):
        data=base64.b64encode((ROOT/"reports"/"main30"/filename).read_bytes()).decode("ascii")
        return f'<img class="chart" alt="{escape(alt)}" src="data:image/png;base64,{data}">'
    sections=[]
    def slide(title, content):
        sections.append("<section><h1>"+escape(title)+"</h1>"+content+"</section>")

    slide("SE421: prompt-engineered fraud review",
          '<p class="lead">Seven instructions, the same flagged synthetic transactions.</p>'
          '<p>Final offline presentation · 30 fixed cases · one repetition · 210 terminal evaluations</p>'
          '<p>Üsküdar University · Samed Gökçenay, Mehmet Ali Onay and Yasin Çınar</p>')
    slide("Method and prompt versions",
          table(["Prompt","Instruction change"],[
              ["M0","Original SE423 reference plus TL context"], ["M1","Basic zero-shot"],
              ["M2","Structured zero-shot reference"], ["M3","M2 plus three Review-eligible examples"],
              ["M4","M2 plus private systematic assessment"], ["M5","M2 plus uncertainty guidance"],
              ["M6","M4 plus incomplete-history guidance"]])+
          '<p>All conditions share one model, three read-only tools, the same cases and the same TL currency context.</p>')
    slide("A saved case, with no API call",
          f"<p class='lead'>{tx['amount']:,.2f} TL · {escape(tx['country'])} · {escape(tx['merchantCategory'])}</p>"+
          table(["Prompt","Saved verdict"],[(r["condition"],r["verdict"]) for r in example])+
          '<p>Illustrative case: the first frozen-order case where M2 and M4 differ. '
          f"The scorer label is {escape(reference['truth'])}; it was kept outside model messages.</p>")
    rows=[]
    for key,s in summary["conditionsSummary"].items():
        m=s["metrics"]
        rows.append([key,fraction(m["selective_accuracy"]),fraction(m["coverage"]),
                     fraction(m["fraud_detection"]),fraction(m["false_approval"])])
    slide("Main comparison: 30 fixed cases",
          table(["Prompt","Correct / decided","Decided / 30","Fraud detected","Fraud approved"],rows)+
          '<p>209 valid decisions and one retained invalid-JSON output. M4 gained 2/30 correct firm decisions over M2; M3 gained 0/30.</p>')
    slide("Decision quality and coverage",
          graphic("decision-quality.png","Main study decision quality and coverage")+
          '<p>Each prompt saw the same 30 cases. More firm decisions did not necessarily mean better fraud detection.</p>')
    repeat=summary["feasibilityRepeatedAgreement"]
    slide("Repeatability and evidence review",
          table(["Feasibility prompt","Same verdict in two runs"],
                [(key,fraction(value)) for key,value in repeat.items()])+
          '<p>Repeatability comes from the separate 112-slot feasibility study. The main 30-case scope has one repetition.</p>'
          '<p>The 21-row evidence-grounding worksheet is blank for human assessment.</p>')
    slide("Conclusion and limits",
          '<p class="lead">Prompt wording changed coverage and errors on matched synthetic cases.</p>'
          '<p>The 30-case scope was adopted after collection began for time and free-endpoint request limits. '
          'The original frozen manifest and all raw results remain preserved.</p>'
          '<p>One hosted model, 19 cards, scripted labels and pending human grounding review limit generalization.</p>')
    page="""<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>SE421 · Final offline presentation</title>
<style>
*{box-sizing:border-box} body{background:#eff3f3;color:#172f37;margin:0;font:clamp(16px,2vw,25px)/1.5 'Source Sans 3',Segoe UI,sans-serif}
main{max-width:1160px;margin:auto;padding:4vh 4vw 12vh}section{background:white;padding:clamp(24px,5vw,72px);min-height:73vh;border-top:7px solid #26636b}
h1{font:600 clamp(32px,4.6vw,66px)/1.06 Georgia,serif;margin:0 0 .6em;letter-spacing:-.025em}
p{max-width:58em}.lead{font-size:1.4em;color:#23565e}table{width:100%;border-collapse:collapse;text-align:left;font-size:.88em}
.chart{display:block;max-width:100%;max-height:48vh;margin:auto;object-fit:contain}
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
