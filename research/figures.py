"""Publication figures from observed counts. Matplotlib is optional for tabular exports."""
from matplotlib import pyplot as plt


def draw(path, status, summaries, pairs):
    labels = list(summaries)
    count = sum(s["cases"] for s in summaries.values())
    caption = f"{status} | {count} attempted case-runs"

    def axes_grid():
        return plt.subplots(2, 2, figsize=(max(9, len(labels) * 1.02), 7.5), constrained_layout=True)

    def measure(ax, key, title, fraction=True):
        for i, summary in enumerate(summaries.values()):
            metric = summary["metrics"][key]
            if metric["value"] is None:
                ax.text(i, .02, "n/a", ha="center", fontsize=8)
                continue
            v = metric["value"]
            ax.bar(i, v, color="#356780")
            ax.annotate(f"{metric['n']}/{metric['d']}", (i, v), xytext=(0, 4),
                        textcoords="offset points", ha="center", fontsize=8)
        if fraction:
            ax.set_ylim(0, 1.18)
        else:
            ax.margins(y=.2)
            ax.set_ylim(bottom=0)
        ax.set_title(title)
        ax.set_xticks(range(len(labels)), labels, rotation=45 if len(labels) > 4 else 0)
        ax.spines[["top", "right"]].set_visible(False)

    fig, axes = axes_grid()
    for ax, key, title in zip(axes.flat, ["selective_accuracy", "coverage", "fraud_precision", "decided_fraud_recall"],
                              ["Correct / decided", "Decided / attempted", "Rejected fraud / rejected", "Rejected fraud / decided fraud"]):
        measure(ax, key, title)
    fig.suptitle(caption)
    fig.savefig(path / "decision-quality.png", dpi=160)
    plt.close(fig)

    fig, axes = axes_grid()
    measure(axes[0,0], "uncertain_rate", "Uncertain / valid decisions")
    measure(axes[0,1], "operational_failure", "Slots with operational failure / attempted")
    measure(axes[1,0], "requests_per_case", "Dispatched requests / attempted case-runs", False)
    measure(axes[1,1], "tools_per_case", "Observed tool calls / attempted case-runs", False)
    fig.suptitle(caption)
    fig.savefig(path / "abstention-and-usage.png", dpi=160)
    plt.close(fig)

    fig, ax = plt.subplots(figsize=(max(8,len(labels)*.95),4.8), constrained_layout=True)
    bottom = [0]*len(labels)
    for name,color,truth,verdict in [
        ("False approvals","#ae513c","Fraud","Approve"), ("False rejections","#d99e49","Legit","Reject"),
        ("Fraud sent to review","#537a81","Fraud","Uncertain"), ("Legitimate sent to review","#98babc","Legit","Uncertain")]:
        values=[s["matrix"][truth][verdict] for s in summaries.values()]
        ax.bar(labels,values,bottom=bottom,label=name,color=color)
        bottom=[a+b for a,b in zip(bottom,values)]
    ax.set_ylabel("Count of terminal decisions")
    ax.tick_params(axis="x", labelrotation=45 if len(labels)>4 else 0)
    ax.legend(loc="upper left",bbox_to_anchor=(1,1))
    ax.set_title(caption+"\nErrors and abstentions by condition")
    fig.savefig(path / "errors-and-abstentions.png", dpi=160)
    plt.close(fig)

    repeat={k:v["agreement"] for k,v in pairs.items() if " vs " in k}
    if repeat:
        fig,ax=plt.subplots(figsize=(8,max(3,len(repeat)*.48)),constrained_layout=True)
        for i,(name,m) in enumerate(repeat.items()):
            if m["value"] is not None:
                ax.barh(i,m["value"],color="#356780")
            ax.text(1.02,i,f"{m['n']}/{m['d']}",va="center")
        ax.set_yticks(range(len(repeat)),list(repeat))
        ax.set_xlim(0,1.15)
        ax.set_xlabel("Equal verdicts / cases with two valid decisions")
        ax.set_title(caption+"\nRepeated-run agreement")
        fig.savefig(path / "agreement.png", dpi=160)
        plt.close(fig)
