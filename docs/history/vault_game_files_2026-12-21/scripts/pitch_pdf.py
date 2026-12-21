#!/usr/bin/env python3
"""Render release/Pitch_one_pager_v1_OPTION.md to a one-page PDF in project files only (PDFs are binaries)."""
import re, os, sys
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib import colors
from reportlab.platypus import SimpleDocTemplate, Paragraph, Table, TableStyle, Spacer
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC=os.path.join(ROOT,"release/Pitch_one_pager_v1_OPTION.md")
OUT="/mnt/project-files/v9-plan/release/pdf/Pitch_one_pager_v1.pdf"
os.makedirs(os.path.dirname(OUT),exist_ok=True)
B=ParagraphStyle("b",fontName="Helvetica",fontSize=8.6,leading=10.8,spaceAfter=3.5)
H1=ParagraphStyle("h1",fontName="Helvetica-Bold",fontSize=15,leading=18,spaceAfter=3,textColor=colors.HexColor("#3A1418"))
H2=ParagraphStyle("h2",fontName="Helvetica-Bold",fontSize=10,leading=12,spaceBefore=5,spaceAfter=2,textColor=colors.HexColor("#8A4B12"))
TC=ParagraphStyle("tc",parent=B,fontSize=8.2,leading=10,spaceAfter=0)
def inl(s):
    s=s.replace("&","&amp;").replace("<","&lt;").replace(">","&gt;")
    s=re.sub(r"\*\*(.+?)\*\*",r"<b>\1</b>",s); s=re.sub(r"\*(.+?)\*",r"<i>\1</i>",s); s=re.sub(r"`(.+?)`",r"\1",s)
    return s
lines=open(SRC).read().split("\n")[1:]  # drop POSITION line
F=[];i=0
while i<len(lines):
    l=lines[i]
    if l.startswith("# "): F.append(Paragraph(inl(l[2:]),H1))
    elif l.startswith("## "): F.append(Paragraph(inl(l[3:]),H2))
    elif l.startswith("|"):
        rows=[]
        while i<len(lines) and lines[i].startswith("|"):
            if not re.match(r"^\|[-| ]+\|$",lines[i]): rows.append([Paragraph(inl(c.strip()),TC) for c in lines[i].strip("|").split("|")])
            i+=1
        t=Table(rows[1:],colWidths=[110,400]); t.setStyle(TableStyle([("GRID",(0,0),(-1,-1),0.3,colors.grey),("VALIGN",(0,0),(-1,-1),"TOP"),("TOPPADDING",(0,0),(-1,-1),1.5),("BOTTOMPADDING",(0,0),(-1,-1),1.5)]))
        F.append(t); continue
    elif re.match(r"^\d+\. ",l): F.append(Paragraph(inl(l),B))
    elif l.strip(): F.append(Paragraph(inl(l),B))
    i+=1
class D(SimpleDocTemplate): pass
d=D(OUT,pagesize=letter,leftMargin=40,rightMargin=40,topMargin=34,bottomMargin=30,title="Pitch one-pager (DRAFT)")
d.build(F)
from pypdf import PdfReader
n=len(PdfReader(OUT).pages); print("pages",n); sys.exit(0 if n==1 else 1)
