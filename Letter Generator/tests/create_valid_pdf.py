from pathlib import Path

path = Path(r"c:\Users\mybdd\OneDrive\Desktop\DANSAM\Every thing coding\Internship Projects\Letter Generator\tests\valid-template.pdf")

parts = [
    b"%PDF-1.4\n",
    b"1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
    b"2 0 obj\n<< /Type /Pages /Count 1 /Kids [3 0 R] >>\nendobj\n",
    b"3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>\nendobj\n",
    b"4 0 obj\n<< /Length 44 >>\nstream\nBT /F1 24 Tf 72 720 Td (Hello PDF) Tj ET\nendstream\nendobj\n",
    b"5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n",
]

xref = []
pos = 0
for part in parts:
    xref.append(pos)
    pos += len(part)

with path.open('wb') as f:
    for part in parts:
        f.write(part)
    xref_start = f.tell()
    f.write(f"xref\n0 {len(parts) + 1}\n".encode('ascii'))
    f.write(b"0000000000 65535 f \n")
    for offset in xref:
        f.write(f"{offset:010d} 00000 n \n".encode('ascii'))
    f.write(f"trailer<< /Size {len(parts) + 1} /Root 1 0 R >>\n".encode('ascii'))
    f.write(f"startxref\n{xref_start}\n%%EOF\n".encode('ascii'))

print(f"Created {path}")
