# UEAB Admission Letter Generator & PDF Engine

This project contains high-fidelity, print-optimized templates for generating official admission letters for the **University of Eastern Africa, Baraton (UEAB)**, supporting three distinct layouts:
1. **TVET Institute Admission Letter** (dual crests, centered info, motto footer, gold SDA logo).
2. **Graduate Program (MED) Admission Letter** (single crest, right side blue strip, acceptance tear-off form, registrar stamp overlay).
3. **Aviation Management / Kenya School of Flying (KSF) Admission Letter** (dual partner headers, airplane vector logo, registrar stamp overlay, scripture footers).

It provides two ways to generate these documents:
1. **Interactive Web Dashboard**: A visual editor where you can input student data, preview the letter in real-time, and download the filled native PDF templates instantly using client-side form filling.
2. **Programmatic API (Python & Node.js)**: Automated scripts to dynamically map coordinates, mask template text, inject AcroFields, and batch-fill letters from databases or student datasets.

---

## 📂 Project Structure

- 📄 [`index.html`](file:///C:/Users/Godbless%20Kusi/.gemini/antigravity/scratch/ueab-letter-generator/index.html) - Main dashboard web UI and A4 template definitions (includes scalable SVG vectors for UEAB crests, KSF airplane logos, signature doodles, and stamps).
- 📄 [`styles.css`](file:///C:/Users/Godbless%20Kusi/.gemini/antigravity/scratch/ueab-letter-generator/styles.css) - Document styling sheets. Built with CSS layout structures and strict `@media print` directives for exact A4 paper dimension matching.
- 📄 [`app.js`](file:///C:/Users/Godbless%20Kusi/.gemini/antigravity/scratch/ueab-letter-generator/app.js) - Script linking form inputs to live letter previews and compiling native PDF downloads via browser `pdf-lib`.
- 📄 [`create_fillable_templates.py`](file:///C:/Users/Godbless%20Kusi/.gemini/antigravity/scratch/ueab-letter-generator/create_fillable_templates.py) - PyMuPDF coordinate-search script that dynamically maps placeholder texts on raw PDFs, covers them, and inserts interactive AcroFields.
- 📄 [`generate_fillable_pdf.js`](file:///C:/Users/Godbless%20Kusi/.gemini/antigravity/scratch/ueab-letter-generator/generate_fillable_pdf.js) - Automated Node.js PDF form-filler (AcroFields) script.

---

## 🚀 How to Run the Solutions

### Option 1: Interactive Browser Mode
This mode is completely client-side.
1. Ensure your local server is running (already hosted at `http://localhost:8000`).
2. Open **[http://localhost:8000](http://localhost:8000)** in your browser.
3. Select your template (**TVET**, **Academic**, or **Aviation**) at the top left.
4. Modify the student fields on the left pane. You will see the letter card update in real-time.
5. Click **Download filled PDF**. The page will fetch the fillable PDF form, populate it with your inputs, flatten the fields, and trigger a native browser download!

### Option 2: Dynamic PDF Form Fields Compiler (Python)
If you update or replace the raw PDF files, this script will dynamically find text locations and insert interactive AcroFields:
1. Place your raw PDF files in the directory:
   - `tvet_template_raw.pdf`
   - `academic_template_raw.pdf`
   - `aviation_template_raw.pdf`
2. Run the compiler:
   ```bash
   python create_fillable_templates.py
   ```
3. Interactive fillable templates (`tvet_template_fillable.pdf`, etc.) will be compiled instantly.

### Option 3: Programmatic PDF Form Filler (Node.js)
1. Run the filler script:
   ```bash
   node generate_fillable_pdf.js
   ```
2. Retrieve filled and flattened PDF letters from the `./output_acrofields/` directory.

---

## 🎨 Implementation Highlights

- **Vibrant & Clean Typography**: Uses official-looking Google Fonts like **Cinzel** (for serif university titles) and **Inter** (for high-readability body text).
- **Scalable Vector Graphics (SVG)**: Custom built vectors representing:
  - **UEAB Crest (TVET)** with "Building Skills" text.
  - **UEAB Crest (Graduate & Aviation)** with "Spiritual, Mental, Physical" labels.
  - **KSF Airplane Logo** with gold/yellow flight loop trails.
  - **SDA Official Logo** (both gold-filled and white-silhouette editions).
  - **Doodle Signatures** & **Distressed Registrar Stamp** (transparent overlays for a realistic stamped feel).
