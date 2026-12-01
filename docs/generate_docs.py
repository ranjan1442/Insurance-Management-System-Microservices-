"""
Converts HLD.md and LLD.md into formatted .docx Word documents.
Run: python docs/generate_docs.py
"""

import re
from docx import Document
from docx.shared import Pt, RGBColor, Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.oxml import OxmlElement


def set_heading_style(paragraph, level):
    colors = {
        1: RGBColor(0x1F, 0x35, 0x64),   # dark navy
        2: RGBColor(0x2E, 0x74, 0xB5),   # blue
        3: RGBColor(0x1F, 0x74, 0x89),   # teal
        4: RGBColor(0x37, 0x37, 0x37),   # dark grey
    }
    sizes = {1: 22, 2: 18, 3: 14, 4: 12}
    run = paragraph.runs[0] if paragraph.runs else paragraph.add_run(paragraph.text)
    run.font.size = Pt(sizes.get(level, 12))
    run.font.color.rgb = colors.get(level, RGBColor(0, 0, 0))
    run.font.bold = True


def add_cover_page(doc, title, subtitle):
    doc.add_paragraph()
    doc.add_paragraph()
    doc.add_paragraph()
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = p.add_run(title)
    run.font.size = Pt(28)
    run.font.bold = True
    run.font.color.rgb = RGBColor(0x1F, 0x35, 0x64)

    p2 = doc.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run2 = p2.add_run(subtitle)
    run2.font.size = Pt(16)
    run2.font.color.rgb = RGBColor(0x2E, 0x74, 0xB5)

    doc.add_paragraph()
    meta = [
        ("Project", "Nexusure — Insurance Management Portal"),
        ("Version", "1.0"),
        ("Date", "May 2026"),
        ("Prepared by", "Engineering Team"),
        ("Status", "Final — BU Review"),
    ]
    for label, value in meta:
        p3 = doc.add_paragraph()
        p3.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r1 = p3.add_run(f"{label}: ")
        r1.font.bold = True
        r1.font.size = Pt(11)
        r2 = p3.add_run(value)
        r2.font.size = Pt(11)

    doc.add_page_break()


def add_code_block(doc, code_text):
    """Add a shaded code block paragraph."""
    para = doc.add_paragraph()
    para.paragraph_format.left_indent = Inches(0.3)
    para.paragraph_format.space_before = Pt(4)
    para.paragraph_format.space_after = Pt(4)

    # Add grey shading
    pPr = para._p.get_or_add_pPr()
    shd = OxmlElement('w:shd')
    shd.set(qn('w:val'), 'clear')
    shd.set(qn('w:color'), 'auto')
    shd.set(qn('w:fill'), 'F2F2F2')
    pPr.append(shd)

    run = para.add_run(code_text)
    run.font.name = 'Courier New'
    run.font.size = Pt(8)
    run.font.color.rgb = RGBColor(0x1A, 0x1A, 0x1A)
    return para


def add_table_from_md(doc, lines):
    """Parse a markdown table and add it as a Word table."""
    rows = []
    for line in lines:
        line = line.strip()
        if not line or set(line.replace('|', '').replace('-', '').replace(' ', '')) == set():
            continue  # skip separator rows
        cells = [c.strip() for c in line.strip('|').split('|')]
        rows.append(cells)

    if len(rows) < 2:
        return

    col_count = max(len(r) for r in rows)
    table = doc.add_table(rows=len(rows), cols=col_count)
    table.style = 'Table Grid'

    for i, row_data in enumerate(rows):
        row = table.rows[i]
        for j, cell_text in enumerate(row_data):
            if j < col_count:
                cell = row.cells[j]
                cell.text = cell_text
                run = cell.paragraphs[0].runs
                if run:
                    run[0].font.size = Pt(9)
                    if i == 0:
                        run[0].font.bold = True
                        # Header row shading
                        tc = cell._tc
                        tcPr = tc.get_or_add_tcPr()
                        shd = OxmlElement('w:shd')
                        shd.set(qn('w:val'), 'clear')
                        shd.set(qn('w:color'), 'auto')
                        shd.set(qn('w:fill'), '2E74B5')
                        tcPr.append(shd)
                        run[0].font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    doc.add_paragraph()


def md_to_docx(md_path, docx_path, doc_title, doc_subtitle):
    doc = Document()

    # Page margins
    for section in doc.sections:
        section.top_margin = Inches(1)
        section.bottom_margin = Inches(1)
        section.left_margin = Inches(1.2)
        section.right_margin = Inches(1.2)

    # Default font
    style = doc.styles['Normal']
    style.font.name = 'Calibri'
    style.font.size = Pt(10)

    add_cover_page(doc, doc_title, doc_subtitle)

    with open(md_path, 'r', encoding='utf-8') as f:
        content = f.read()

    lines = content.split('\n')
    i = 0
    in_code_block = False
    code_lines = []
    table_lines = []
    in_table = False

    while i < len(lines):
        line = lines[i]

        # Code block start/end
        if line.strip().startswith('```'):
            if not in_code_block:
                in_code_block = True
                code_lines = []
            else:
                in_code_block = False
                if code_lines:
                    add_code_block(doc, '\n'.join(code_lines))
                code_lines = []
            i += 1
            continue

        if in_code_block:
            code_lines.append(line)
            i += 1
            continue

        # Table detection
        if '|' in line and line.strip().startswith('|'):
            table_lines.append(line)
            i += 1
            continue
        else:
            if table_lines:
                add_table_from_md(doc, table_lines)
                table_lines = []

        # Headings
        if line.startswith('# '):
            p = doc.add_heading(line[2:].strip(), level=1)
            set_heading_style(p, 1)
        elif line.startswith('## '):
            p = doc.add_heading(line[3:].strip(), level=2)
            set_heading_style(p, 2)
        elif line.startswith('### '):
            p = doc.add_heading(line[4:].strip(), level=3)
            set_heading_style(p, 3)
        elif line.startswith('#### '):
            p = doc.add_heading(line[5:].strip(), level=4)
            set_heading_style(p, 4)

        # Horizontal rule
        elif line.strip() in ('---', '***', '___'):
            p = doc.add_paragraph()
            pPr = p._p.get_or_add_pPr()
            pBdr = OxmlElement('w:pBdr')
            bottom = OxmlElement('w:bottom')
            bottom.set(qn('w:val'), 'single')
            bottom.set(qn('w:sz'), '6')
            bottom.set(qn('w:space'), '1')
            bottom.set(qn('w:color'), '2E74B5')
            pBdr.append(bottom)
            pPr.append(pBdr)

        # Bullet list
        elif line.startswith('- ') or line.startswith('* '):
            text = line[2:].strip()
            text = re.sub(r'\*\*(.*?)\*\*', r'\1', text)
            text = re.sub(r'`(.*?)`', r'\1', text)
            p = doc.add_paragraph(style='List Bullet')
            p.paragraph_format.left_indent = Inches(0.3)
            run = p.add_run(text)
            run.font.size = Pt(10)

        # Numbered list
        elif re.match(r'^\d+\. ', line):
            text = re.sub(r'^\d+\. ', '', line).strip()
            text = re.sub(r'\*\*(.*?)\*\*', r'\1', text)
            p = doc.add_paragraph(style='List Number')
            p.paragraph_format.left_indent = Inches(0.3)
            run = p.add_run(text)
            run.font.size = Pt(10)

        # Bold line (standalone)
        elif line.strip().startswith('**') and line.strip().endswith('**'):
            text = line.strip().strip('**')
            p = doc.add_paragraph()
            run = p.add_run(text)
            run.font.bold = True
            run.font.size = Pt(10)

        # Empty line
        elif line.strip() == '':
            pass  # skip blank lines (spacing handled by paragraph spacing)

        # Normal paragraph
        else:
            text = line.strip()
            if not text:
                i += 1
                continue
            # Strip inline markdown
            text = re.sub(r'\*\*(.*?)\*\*', r'\1', text)
            text = re.sub(r'`(.*?)`', r'\1', text)
            text = re.sub(r'\[(.*?)\]\(.*?\)', r'\1', text)
            p = doc.add_paragraph()
            run = p.add_run(text)
            run.font.size = Pt(10)

        i += 1

    # Flush any remaining table
    if table_lines:
        add_table_from_md(doc, table_lines)

    doc.save(docx_path)
    print(f"Saved: {docx_path}")


if __name__ == '__main__':
    md_to_docx(
        'docs/HLD.md',
        'docs/HLD.docx',
        'High-Level Design',
        'Nexusure — Insurance Management Portal'
    )
    md_to_docx(
        'docs/LLD.md',
        'docs/LLD.docx',
        'Low-Level Design',
        'Nexusure — Insurance Management Portal'
    )
    print("\nDone. Files saved to docs/HLD.docx and docs/LLD.docx")
