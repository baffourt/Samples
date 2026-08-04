let pdfDoc = null;
let scale = 1.2;
let selectedFieldIdx = null;
let addFieldMode = null; // 'Text', 'MultilineText', etc.
let currentPage = 1;
let totalPages = 1;
let currentPageTextLines = [];

const overlay = document.getElementById('editor-overlay');
const canvas = document.getElementById('pdf-canvas');
const ctx = canvas.getContext('2d');

// Load PDF.js worker (served locally from wwwroot/lib/pdfjs)
if (typeof pdfjsLib !== 'undefined') {
    pdfjsLib.GlobalWorkerOptions.workerSrc = '/lib/pdfjs/build/pdf.worker.min.js';
} else {
    console.error('pdfjsLib failed to load. Check that /lib/pdfjs/build/pdf.min.js is reachable.');
}

// Init editor on load
window.addEventListener('DOMContentLoaded', async () => {
    if (typeof pdfjsLib === 'undefined') {
        alert('The PDF rendering library failed to load, so the template editor cannot start. Please reload the page.');
        return;
    }
    await loadPdfTemplate();
    renderOverlayFields();
});

async function loadPdfTemplate() {
    const url = `/Template/FileData/${templateId}`;
    try {
        const loadingTask = pdfjsLib.getDocument(url);
        pdfDoc = await loadingTask.promise;
        totalPages = pdfDoc.numPages;
        await renderCurrentPage();
        initDrawEventListeners();
        updatePageIndicator();
    } catch (e) {
        console.error('Error loading PDF layout:', e);
        alert('Could not render PDF template in editor');
    }
}

async function renderCurrentPage() {
    const page = await pdfDoc.getPage(currentPage);

    const viewport = page.getViewport({ scale: scale });
    canvas.width = viewport.width;
    canvas.height = viewport.height;

    // Match overlay wrapper size to PDF size
    const wrapper = document.getElementById('pdf-wrapper');
    wrapper.style.width = `${viewport.width}px`;
    wrapper.style.height = `${viewport.height}px`;

    const renderContext = {
        canvasContext: ctx,
        viewport: viewport
    };
    await page.render(renderContext).promise;

    // Cache real text line positions (in overlay pixel space) so newly placed
    // fields can snap to the nearest actual line of text instead of landing
    // wherever the user happened to click.
    try {
        const textContent = await page.getTextContent();
        currentPageTextLines = textContent.items
            .filter(item => item.str && item.str.trim().length > 0)
            .map(item => {
                const tx = pdfjsLib.Util.transform(viewport.transform, item.transform);
                return { x: tx[4], y: tx[5], height: Math.hypot(tx[2], tx[3]) };
            });
    } catch (e) {
        currentPageTextLines = [];
    }

    renderOverlayFields();
}

function findNearestTextLine(clickY, maxDistance = 18) {
    let nearest = null;
    let minDist = maxDistance;
    for (const line of currentPageTextLines) {
        const dist = Math.abs(line.y - clickY);
        if (dist < minDist) {
            minDist = dist;
            nearest = line;
        }
    }
    return nearest;
}

function updatePageIndicator() {
    const el = document.getElementById('page-indicator');
    if (el) el.innerText = `Page ${currentPage} of ${totalPages}`;
    const prevBtn = document.getElementById('prev-page-btn');
    const nextBtn = document.getElementById('next-page-btn');
    if (prevBtn) prevBtn.disabled = currentPage <= 1;
    if (nextBtn) nextBtn.disabled = currentPage >= totalPages;
}

async function goToPage(delta) {
    const target = currentPage + delta;
    if (target < 1 || target > totalPages) return;
    currentPage = target;
    selectedFieldIdx = null;
    document.getElementById('field-properties-panel').style.display = 'none';
    document.getElementById('no-field-selected').style.display = 'block';
    await renderCurrentPage();
    updatePageIndicator();
}

function renderFieldList() {
    const listEl = document.getElementById('field-list');
    const noFieldsMsg = document.getElementById('no-fields-message');
    document.getElementById('field-count').innerText = fields.length;

    // Clear everything except the "no fields" placeholder element
    Array.from(listEl.querySelectorAll('.field-list-item')).forEach(el => el.remove());

    if (fields.length === 0) {
        noFieldsMsg.style.display = 'block';
        return;
    }
    noFieldsMsg.style.display = 'none';

    fields.forEach((f, idx) => {
        const item = document.createElement('div');
        item.className = `field-list-item ${idx === selectedFieldIdx ? 'active' : ''}`;

        const name = document.createElement('span');
        name.className = 'field-list-name';
        name.innerText = f.displayName || f.fieldName;
        item.appendChild(name);

        const meta = document.createElement('span');
        meta.className = 'field-list-meta';
        const pageLabel = totalPages > 1 ? `p.${f.pageNumber || 1} · ` : '';
        meta.innerText = `${pageLabel}${f.fieldType}`;
        item.appendChild(meta);

        item.addEventListener('click', () => selectFieldAnyPage(idx));
        listEl.appendChild(item);
    });
}

async function selectFieldAnyPage(idx) {
    const f = fields[idx];
    if (!f) return;
    const targetPage = f.pageNumber || 1;
    if (targetPage !== currentPage) {
        currentPage = targetPage;
        await renderCurrentPage();
        updatePageIndicator();
    }
    selectField(idx);
}

function renderOverlayFields() {
    overlay.innerHTML = '';
    fields.forEach((f, idx) => {
        const fieldPage = f.pageNumber || 1;
        if (fieldPage !== currentPage) return;

        const box = document.createElement('div');
        box.className = `field-box ${idx === selectedFieldIdx ? 'active' : ''}`;
        box.style.left = `${f.x * scale}px`;
        box.style.top = `${f.y * scale}px`;
        box.style.width = `${f.width * scale}px`;
        box.style.height = `${f.height * scale}px`;
        
        const label = document.createElement('span');
        label.className = 'field-label';
        label.innerText = f.displayName || f.fieldName;
        box.appendChild(label);

        // Resize handler (bottom right)
        const resizer = document.createElement('div');
        resizer.className = 'resizer br';
        resizer.addEventListener('mousedown', (e) => startResize(e, idx));
        box.appendChild(resizer);

        // Click to select
        box.addEventListener('mousedown', (e) => {
            if (e.target.classList.contains('resizer')) return;
            selectField(idx);
            startDrag(e, idx);
        });

        overlay.appendChild(box);
    });

    renderFieldList();
}

function selectField(idx) {
    selectedFieldIdx = idx;
    const f = fields[idx];
    
    document.getElementById('no-field-selected').style.display = 'none';
    const panel = document.getElementById('field-properties-panel');
    panel.style.display = 'block';

    document.getElementById('prop-fieldname').value = f.fieldName;
    document.getElementById('prop-displayname').value = f.displayName || '';
    document.getElementById('prop-fieldtype').value = f.fieldType;
    document.getElementById('prop-required').checked = f.required;

    renderOverlayFields();
}

function updateSelectedFieldProperty(prop, val) {
    if (selectedFieldIdx === null) return;
    const f = fields[selectedFieldIdx];

    if (prop === 'displayName') {
        f.displayNameTouched = true;
    }
    if (prop === 'fieldName' && !f.displayNameTouched) {
        // Keep the visible label in sync until the user customizes it separately,
        // so editing the Field ID gives immediate visible feedback everywhere.
        f.displayName = val;
        document.getElementById('prop-displayname').value = val;
    }

    f[prop] = val;
    renderOverlayFields();
}

function deleteSelectedField() {
    if (selectedFieldIdx === null) return;
    fields.splice(selectedFieldIdx, 1);
    selectedFieldIdx = null;
    
    document.getElementById('field-properties-panel').style.display = 'none';
    document.getElementById('no-field-selected').style.display = 'block';
    
    renderOverlayFields();
}

// Drag Field Logic
function startDrag(e, idx) {
    e.preventDefault();
    const startX = e.clientX;
    const startY = e.clientY;
    const initialLeft = fields[idx].x * scale;
    const initialTop = fields[idx].y * scale;

    function doDrag(ev) {
        const dx = ev.clientX - startX;
        const dy = ev.clientY - startY;
        
        // Bounds checking
        let newLeft = Math.max(0, initialLeft + dx);
        let newTop = Math.max(0, initialTop + dy);
        
        fields[idx].x = newLeft / scale;
        fields[idx].y = newTop / scale;
        
        renderOverlayFields();
    }

    function stopDrag() {
        document.removeEventListener('mousemove', doDrag);
        document.removeEventListener('mouseup', stopDrag);
    }

    document.addEventListener('mousemove', doDrag);
    document.addEventListener('mouseup', stopDrag);
}

// Resize Field Logic
function startResize(e, idx) {
    e.preventDefault();
    e.stopPropagation();
    const startX = e.clientX;
    const startY = e.clientY;
    const initialW = fields[idx].width * scale;
    const initialH = fields[idx].height * scale;

    function doResize(ev) {
        const dx = ev.clientX - startX;
        const dy = ev.clientY - startY;

        fields[idx].width = Math.max(20, initialW + dx) / scale;
        fields[idx].height = Math.max(10, initialH + dy) / scale;

        renderOverlayFields();
    }

    function stopResize() {
        document.removeEventListener('mousemove', doResize);
        document.removeEventListener('mouseup', stopResize);
    }

    document.addEventListener('mousemove', doResize);
    document.addEventListener('mouseup', stopResize);
}

// Click/Add New Field Logic
const DEFAULT_FIELD_WIDTH = 150;
const DEFAULT_FIELD_HEIGHT = 20;

function startAddFieldMode(type) {
    addFieldMode = type;
    document.getElementById('add-field-banner').style.display = 'block';
    overlay.style.cursor = 'crosshair';
}

function slugify(text) {
    return text
        .trim()
        .toLowerCase()
        .replace(/[^a-z0-9]+/g, '_')
        .replace(/^_+|_+$/g, '') || 'field';
}

function initDrawEventListeners() {
    overlay.addEventListener('click', (e) => {
        if (!addFieldMode || e.target !== overlay) return;

        const rect = overlay.getBoundingClientRect();
        const clickX = e.clientX - rect.left;
        const clickY = e.clientY - rect.top;

        // Snap to the nearest actual line of text on the page, if one is close by,
        // so the field lands aligned with real content instead of exactly where
        // the mouse happened to be (which is rarely pixel-perfect).
        const nearestLine = findNearestTextLine(clickY);
        let left, top;
        if (nearestLine) {
            left = Math.max(0, clickX - DEFAULT_FIELD_WIDTH / 2);
            top = Math.max(0, nearestLine.y - nearestLine.height * 0.85);
        } else {
            left = Math.max(0, clickX - DEFAULT_FIELD_WIDTH / 2);
            top = Math.max(0, clickY - DEFAULT_FIELD_HEIGHT / 2);
        }

        const typedMode = addFieldMode; // capture before it's reset
        addFieldMode = null;
        document.getElementById('add-field-banner').style.display = 'none';
        overlay.style.cursor = 'default';

        const friendlyName = prompt('What should this field be called? (e.g. "Student Name", "Admission Date")', '');
        const label = (friendlyName && friendlyName.trim()) ? friendlyName.trim() : `New Field ${fields.length + 1}`;
        const technicalId = slugify(friendlyName && friendlyName.trim() ? friendlyName : `field_${Date.now() % 10000}`);

        const newField = {
            fieldName: technicalId,
            displayName: label,
            displayNameTouched: true,
            fieldType: typedMode,
            pageNumber: currentPage,
            x: left / scale,
            y: top / scale,
            width: DEFAULT_FIELD_WIDTH / scale,
            height: DEFAULT_FIELD_HEIGHT / scale,
            required: false,
            defaultValue: ''
        };
        fields.push(newField);
        selectField(fields.length - 1);
        renderOverlayFields();
    });
}

// Rename Template
async function renameTemplate() {
    const input = document.getElementById('template-name-input');
    const newName = input.value.trim();
    if (!newName) {
        alert('Template name cannot be empty.');
        return;
    }

    try {
        const response = await fetch(`/Template/Rename/${templateId}`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ name: newName })
        });

        if (response.ok) {
            document.title = `Edit - ${newName} - UEAB Letter Engine`;
        } else {
            const err = await response.json();
            alert(`Error renaming template: ${err.message || 'Unknown error'}`);
        }
    } catch (e) {
        alert('Connection error. Could not rename template.');
    }
}

// Save Changes to Server
async function saveTemplateChanges() {
    try {
        const response = await fetch(`/Template/SaveFields?templateId=${templateId}`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(fields)
        });

        if (response.ok) {
            alert('All changes saved and synchronized successfully!');
        } else {
            const err = await response.json();
            alert(`Error saving changes: ${err.message || 'Unknown error'}`);
        }
    } catch (e) {
        alert('Connection error. Could not save changes.');
    }
}
