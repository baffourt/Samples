let activeTemplate = null;
let currentValues = {};
let pdfjsDoc = null;
let previewDebounceTimer = null;
let previewCurrentPage = 1;

// Init PDF.js (served locally from wwwroot/lib/pdfjs)
if (typeof pdfjsLib !== 'undefined') {
    pdfjsLib.GlobalWorkerOptions.workerSrc = '/lib/pdfjs/build/pdf.worker.min.js';
} else {
    console.error('pdfjsLib failed to load. Check that /lib/pdfjs/build/pdf.min.js is reachable.');
}

function loadSelectedTemplate(templateId) {
    if (!templateId) {
        document.getElementById('no-template-selected').style.display = 'block';
        const container = document.getElementById('dynamic-fields-container');
        container.style.display = 'none';
        container.innerHTML = '';
        document.getElementById('preview-workspace-placeholder').style.display = 'block';
        document.getElementById('pdf-preview-wrapper').style.display = 'none';
        document.getElementById('download-btn').disabled = true;
        activeTemplate = null;
        currentValues = {};
        return;
    }

    activeTemplate = templates.find(t => t.templateId == templateId);
    if (!activeTemplate) return;

    previewCurrentPage = 1;

    // Show panel
    document.getElementById('no-template-selected').style.display = 'none';
    const container = document.getElementById('dynamic-fields-container');
    container.style.display = 'flex';
    container.innerHTML = '';

    currentValues = {};

    // Generate fields
    activeTemplate.fields.forEach(f => {
        currentValues[f.fieldName] = f.defaultValue || '';

        const group = document.createElement('div');
        group.className = 'form-group';

        const label = document.createElement('label');
        label.className = 'form-label text-muted small fw-semibold mb-1';
        label.innerText = f.displayName || f.fieldName;
        if (f.required) {
            label.innerHTML += ' <span class="text-danger">*</span>';
        }
        group.appendChild(label);

        const input = document.createElement('input');
        input.type = f.fieldType.toLowerCase() === 'number' ? 'number' : 
                     f.fieldType.toLowerCase() === 'email' ? 'email' : 'text';
        input.className = 'form-control form-control-custom fw-semibold';
        input.style.padding = '10px 14px';
        input.value = currentValues[f.fieldName];
        
        // Listen to field input
        input.addEventListener('input', (e) => {
            currentValues[f.fieldName] = e.target.value;
            triggerPreviewUpdate();
        });

        group.appendChild(input);
        container.appendChild(group);
    });

    document.getElementById('download-btn').disabled = false;
    document.getElementById('preview-workspace-placeholder').style.display = 'none';
    document.getElementById('pdf-preview-wrapper').style.display = 'flex';

    // Perform initial preview draw
    triggerPreviewUpdate();
}

function triggerPreviewUpdate() {
    clearTimeout(previewDebounceTimer);
    // Debounce to prevent rapid rendering requests while typing
    previewDebounceTimer = setTimeout(async () => {
        await updatePdfPreview();
    }, 300);
}

async function updatePdfPreview() {
    if (!activeTemplate) return;

    const url = `/Template/FillPreview/${activeTemplate.templateId}`;
    try {
        const response = await fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(currentValues)
        });

        if (!response.ok) throw new Error('Preview rendering failed');

        const arrayBuffer = await response.arrayBuffer();
        const loadingTask = pdfjsLib.getDocument({ data: new Uint8Array(arrayBuffer) });
        pdfjsDoc = await loadingTask.promise;
        if (previewCurrentPage > pdfjsDoc.numPages) previewCurrentPage = 1;

        await renderPreviewPage();
    } catch (e) {
        console.error('Error rendering live preview:', e);
    }
}

async function renderPreviewPage() {
    if (!pdfjsDoc) return;
    const page = await pdfjsDoc.getPage(previewCurrentPage);
    const canvas = document.getElementById('preview-canvas');
    const ctx = canvas.getContext('2d');

    const viewport = page.getViewport({ scale: 1.3 });
    canvas.width = viewport.width;
    canvas.height = viewport.height;

    const renderContext = {
        canvasContext: ctx,
        viewport: viewport
    };
    await page.render(renderContext).promise;
    updatePreviewPageIndicator();
}

function updatePreviewPageIndicator() {
    const el = document.getElementById('preview-page-indicator');
    const total = pdfjsDoc ? pdfjsDoc.numPages : 1;
    if (el) el.innerText = `Page ${previewCurrentPage} of ${total}`;
    const prevBtn = document.getElementById('preview-prev-page-btn');
    const nextBtn = document.getElementById('preview-next-page-btn');
    if (prevBtn) prevBtn.disabled = previewCurrentPage <= 1;
    if (nextBtn) nextBtn.disabled = !pdfjsDoc || previewCurrentPage >= pdfjsDoc.numPages;
    const nav = document.getElementById('preview-page-nav');
    if (nav) nav.style.display = (pdfjsDoc && pdfjsDoc.numPages > 1) ? 'flex' : 'none';
}

async function goToPreviewPage(delta) {
    if (!pdfjsDoc) return;
    const target = previewCurrentPage + delta;
    if (target < 1 || target > pdfjsDoc.numPages) return;
    previewCurrentPage = target;
    await renderPreviewPage();
}

async function downloadLetter() {
    if (!activeTemplate) return;

    const url = `/Template/FillPreview/${activeTemplate.templateId}`;
    try {
        const response = await fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(currentValues)
        });

        if (!response.ok) throw new Error('Download generation failed');

        const blob = await response.blob();
        const downloadUrl = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = downloadUrl;
        a.download = `${activeTemplate.name.replace(/\s+/g, '_')}_Generated.pdf`;
        document.body.appendChild(a);
        a.click();
        a.remove();
        window.URL.revokeObjectURL(downloadUrl);
    } catch (e) {
        alert('Could not download filled letter.');
    }
}
