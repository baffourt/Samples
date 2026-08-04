import { useEffect, useMemo, useState } from 'react';
import {
  ChevronLeft,
  ChevronRight,
  FileText,
  FileUp,
  Mail,
  Plus,
  Printer,
  ShieldCheck,
  Sparkles,
  Trash2,
  UploadCloud,
  XCircle,
  Edit3,
} from 'lucide-react';
import FieldCreationModal from './FieldCreationModal';

const STORAGE_KEY = 'letter-generator-wizard-draft';
const PROCESS_MODES = [
  { value: 'All', label: 'All records' },
  { value: 'ValidOnly', label: 'Valid records only' },
  { value: 'FlaggedWithBlanks', label: 'Flagged records with blanks' },
];
const OUTPUT_MODES = [
  { value: 'Print', label: 'Print / export PDFs' },
  { value: 'Email', label: 'Send by email' },
];

const initialUploadState = {
  name: '',
  description: '',
  programType: 'Admissions',
};

export default function LetterWizard() {
  const [step, setStep] = useState(1);
  const [templates, setTemplates] = useState([]);
  const [selectedTemplateId, setSelectedTemplateId] = useState(null);
  const [selectedTemplate, setSelectedTemplate] = useState(null);
  const [fieldMappings, setFieldMappings] = useState([]);
  const [templateUpload, setTemplateUpload] = useState(initialUploadState);
  const [templateFile, setTemplateFile] = useState(null);
  const [isUploadingTemplate, setIsUploadingTemplate] = useState(false);
  const [csvFile, setCsvFile] = useState(null);
  const [csvFileName, setCsvFileName] = useState('');
  const [validationReport, setValidationReport] = useState(null);
  const [outputMode, setOutputMode] = useState('Print');
  const [processMode, setProcessMode] = useState('All');
  const [emailSubject, setEmailSubject] = useState('Admission letter from our office');
  const [emailBody, setEmailBody] = useState('Dear student,\n\nPlease review your admission letter attached.');
  const [batchJobId, setBatchJobId] = useState(null);
  const [batchStatus, setBatchStatus] = useState(null);
  const [pollingEnabled, setPollingEnabled] = useState(false);
  const [pdfPreviewUrl, setPdfPreviewUrl] = useState('');
  const [previewHtml, setPreviewHtml] = useState('');
  const [isLoadingPreview, setIsLoadingPreview] = useState(false);
  const [previewError, setPreviewError] = useState('');
  const [isSavingMappings, setIsSavingMappings] = useState(false);
  const [isValidatingCsv, setIsValidatingCsv] = useState(false);
  const [isSubmittingBatch, setIsSubmittingBatch] = useState(false);
  const [isEditingTemplate, setIsEditingTemplate] = useState(false);
  const [templateEditDraft, setTemplateEditDraft] = useState({
    name: '',
    description: '',
    programType: 'Admissions',
    defaultHeaderLogoUrl: '',
    defaultSignatureImageUrl: '',
    defaultSignatoryName: '',
    defaultSignatoryTitle: '',
  });
  const [isFieldModalOpen, setIsFieldModalOpen] = useState(false);
  const [customFields, setCustomFields] = useState([]);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');

  useEffect(() => {
    loadTemplates();
    restoreDraft();
  }, []);

  useEffect(() => {
    return () => {
      if (pdfPreviewUrl && pdfPreviewUrl.startsWith('blob:')) URL.revokeObjectURL(pdfPreviewUrl);
    };
  }, [pdfPreviewUrl]);

  useEffect(() => {
    const draft = {
      step,
      selectedTemplateId,
      templateUpload,
      csvFileName,
      fieldMappings,
      outputMode,
      processMode,
      emailSubject,
      emailBody,
      batchJobId,
    };
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(draft));
  }, [step, selectedTemplateId, templateUpload, csvFileName, fieldMappings, outputMode, processMode, emailSubject, emailBody, batchJobId]);

  useEffect(() => {
    if (!batchJobId) return;
    setPollingEnabled(true);
  }, [batchJobId]);

  useEffect(() => {
    if (!pollingEnabled || !batchJobId) return undefined;

    let cancelled = false;
    const interval = window.setInterval(async () => {
      if (cancelled) return;
      await refreshBatchStatus();
    }, 2800);

    refreshBatchStatus();

    return () => {
      cancelled = true;
      window.clearInterval(interval);
    };
  }, [pollingEnabled, batchJobId]);

  const normalizeTemplate = (template) => ({
    Id: template.Id ?? template.id,
    Name: template.Name ?? template.name,
    Description: template.Description ?? template.description,
    ProgramType: template.ProgramType ?? template.programType,
    BodyHtml: template.BodyHtml ?? template.bodyHtml,
    BaseCss: template.BaseCss ?? template.baseCss,
    DefaultHeaderLogoUrl: template.DefaultHeaderLogoUrl ?? template.defaultHeaderLogoUrl,
    DefaultSignatureImageUrl: template.DefaultSignatureImageUrl ?? template.defaultSignatureImageUrl,
    DefaultSignatoryName: template.DefaultSignatoryName ?? template.defaultSignatoryName,
    DefaultSignatoryTitle: template.DefaultSignatoryTitle ?? template.defaultSignatoryTitle,
    TemplateFields: template.TemplateFields ?? template.templateFields ?? [],
    PdfUrl: template.PdfUrl ?? template.pdfUrl ?? '',
    CreatedAt: template.CreatedAt ?? template.createdAt,
    LastModified: template.LastModified ?? template.lastModified,
  });

  const loadTemplates = async () => {
    try {
      console.log('Loading templates from /api/templates');
      const response = await fetch('/api/templates');
      console.log('Response status:', response.status);

      if (!response.ok) {
        const errorText = await response.text();
        console.error('Failed to load templates:', errorText);
        throw new Error(errorText || 'Unable to load templates.');
      }

      const data = await response.json();
      console.log('Templates loaded:', data);
      setTemplates((data || []).map(normalizeTemplate));
    } catch (err) {
      console.error('Error loading templates:', err);
      setError(err?.message || 'Failed to load saved templates.');
    }
  };

  const loadCustomFields = async (templateId) => {
    try {
      const response = await fetch(`/api/templates/${templateId}/customfields`);
      if (!response.ok) throw new Error('Failed to load custom fields');
      const data = await response.json();
      setCustomFields(data || []);
      // Update field mappings to use custom fields
      setFieldMappings((data || []).map(field => ({
        FieldId: field.id,
        FieldName: field.fieldName,
        Label: field.label,
        FieldType: field.fieldType,
        IsRequired: field.isRequired,
        CsvColumnName: field.csvColumnName || '',
      })));
    } catch (err) {
      console.error('Error loading custom fields:', err);
      setCustomFields([]);
    }
  };

  const restoreDraft = async () => {
    try {
      const raw = window.localStorage.getItem(STORAGE_KEY);
      if (!raw) return;
      const draft = JSON.parse(raw);
      if (!draft) return;
      if (draft.selectedTemplateId) {
        await loadTemplate(draft.selectedTemplateId, false);
      }
      setStep(draft.step || 1);
      setTemplateUpload(draft.templateUpload || initialUploadState);
      setCsvFileName(draft.csvFileName || '');
      setFieldMappings(draft.fieldMappings || []);
      setOutputMode(draft.outputMode || 'Print');
      setProcessMode(draft.processMode || 'All');
      setEmailSubject(draft.emailSubject || 'Admission letter from our office');
      setEmailBody(draft.emailBody || 'Dear student,\n\nPlease review your admission letter attached.');
      setBatchJobId(draft.batchJobId || null);
    } catch {
    }
  };

  const loadTemplate = async (templateId, scroll = true) => {
    try {
      const response = await fetch(`/api/templates/${templateId}`);
      if (!response.ok) {
        throw new Error('Unable to load template details.');
      }
      const template = normalizeTemplate(await response.json());
      setSelectedTemplateId(templateId);
      setSelectedTemplate(template);
      
      // Load custom fields instead of template fields
      await loadCustomFields(templateId);
      
      setTemplateEditDraft({
        name: template.Name ?? template.name ?? '',
        description: template.Description ?? template.description ?? '',
        programType: template.ProgramType ?? template.programType ?? '',
        defaultHeaderLogoUrl: template.DefaultHeaderLogoUrl ?? template.defaultHeaderLogoUrl ?? '',
        defaultSignatureImageUrl: template.DefaultSignatureImageUrl ?? template.defaultSignatureImageUrl ?? '',
        defaultSignatoryName: template.DefaultSignatoryName ?? template.defaultSignatoryName ?? '',
        defaultSignatoryTitle: template.DefaultSignatoryTitle ?? template.defaultSignatoryTitle ?? '',
      });
      setIsEditingTemplate(false);
      setValidationReport(null);
      setCsvFile(null);
      if (scroll) {
        window.scrollTo({ top: 0, behavior: 'smooth' });
      }
    } catch (err) {
      setError(err?.message || 'Unable to load selected template.');
    }
  };

  const createTemplateFromUpload = async () => {
    console.log('=== Starting Template Upload ===');
    console.log('Template name:', templateUpload.name);
    console.log('Template file:', templateFile);
    console.log('Program type:', templateUpload.programType);

    // Validation
    if (!templateUpload.name.trim()) {
      setError('⚠️ Please provide a template name.');
      console.error('Validation failed: No template name');
      setTimeout(() => setError(''), 5000);
      return;
    }

    if (!templateFile) {
      setError('⚠️ Please select a PDF file.');
      console.error('Validation failed: No file selected');
      setTimeout(() => setError(''), 5000);
      return;
    }

    setError('');
    setIsUploadingTemplate(true);

    try {
      console.log('Creating FormData...');
      const formData = new FormData();
      formData.append('Name', templateUpload.name);
      formData.append('Description', templateUpload.description);
      formData.append('ProgramType', templateUpload.programType);
      formData.append('TemplateFile', templateFile, templateFile.name);

      console.log('FormData created. Sending to /api/templates/upload');
      console.log('File name:', templateFile.name);
      console.log('File size:', templateFile.size);

      const response = await fetch('/api/templates/upload', {
        method: 'POST',
        body: formData,
      });

      console.log('Response received. Status:', response.status);

      if (!response.ok) {
        const errorText = await response.text();
        console.error('Upload failed:', errorText);
        throw new Error(errorText || 'Unable to upload template.');
      }

      const result = await response.json();
      console.log('Upload successful. Result:', result);

      const templateId = result.templateId ?? result.TemplateId;
      if (!templateId) {
        console.error('No template ID in response');
        throw new Error('Unable to determine uploaded template ID.');
      }

      // Show success message with field detection info
      const fieldCount = result.fieldCount || result.FieldCount || 0;
      const fieldsDetected = result.fieldsDetected ?? result.FieldsDetected ?? true;

      if (fieldsDetected) {
        setSuccessMessage(`✅ Template uploaded successfully! ${fieldCount} form fields detected and mapped.`);
      } else {
        setSuccessMessage('⚠️ Template uploaded but no form fields were detected. You may need to manually add field mappings.');
      }

      // Clear success message after 5 seconds
      setTimeout(() => setSuccessMessage(''), 5000);

      console.log('Loading templates...');
      await loadTemplates();
      console.log('Loading template with ID:', templateId);
      await loadTemplate(templateId);

      console.log('Moving to step 2');
      setStep(2);
      setTemplateFile(null);
      setTemplateUpload(initialUploadState);
    } catch (err) {
      setError(err?.message || 'Template upload failed.');
    } finally {
      setIsUploadingTemplate(false);
    }
  };

  const handleDetectFile = async (file) => {
    if (!file) return;
    setTemplateFile(file);
    if (pdfPreviewUrl && pdfPreviewUrl.startsWith('blob:')) URL.revokeObjectURL(pdfPreviewUrl);
    const url = URL.createObjectURL(file);
    setPdfPreviewUrl(url);

    setIsDetectingTemplate(true);
    setError('');
    try {
      const formData = new FormData();
      formData.append('templateFile', file, file.name);
      const res = await fetch('/api/templates/detect', { method: 'POST', body: formData });
      if (!res.ok) {
        const txt = await res.text();
        throw new Error(txt || 'Template detect failed');
      }
      const acro = await res.json();
      const mapped = (acro || []).map((f, idx) => ({
        FieldId: idx + 1,
        FieldName: f.Name || f.FieldName || `Field${idx + 1}`,
        Label: f.Name || f.FieldName || `Field ${idx + 1}`,
        FieldType: f.FieldType || 'Text',
        CsvColumnName: f.Name || '',
        IsRequired: false,
      }));
      setFieldMappings(mapped);
    } catch (err) {
      setError(err?.message || 'Failed to detect fields from PDF');
    } finally {
      setIsDetectingTemplate(false);
    }
  };

  const saveFieldMappings = async () => {
    if (!selectedTemplateId) return;
    setError('');
    setIsSavingMappings(true);
    try {
      const response = await fetch(`/api/templates/${selectedTemplateId}/fields`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ FieldMappings: fieldMappings }),
      });
      if (!response.ok) {
        const body = await response.text();
        throw new Error(body || 'Unable to save field mappings.');
      }
      await loadTemplate(selectedTemplateId);
      setError('Field mappings saved.');
    } catch (err) {
      setError(err?.message || 'Failed to save field mappings.');
    } finally {
      setIsSavingMappings(false);
    }
  };

  const saveTemplateUpdate = async () => {
    if (!selectedTemplateId) return;
    setError('');
    try {
      const payload = {
        ...templateEditDraft,
        BodyHtml: selectedTemplate?.BodyHtml ?? selectedTemplate?.bodyHtml ?? '',
      };

      const response = await fetch(`/api/templates/${selectedTemplateId}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (!response.ok) {
        const body = await response.text();
        throw new Error(body || 'Unable to update template.');
      }

      await loadTemplate(selectedTemplateId);
      await loadTemplates();
      setIsEditingTemplate(false);
      setError('Template updated successfully.');
    } catch (err) {
      setError(err?.message || 'Failed to update template.');
    }
  };

  const deleteTemplate = async (templateId = selectedTemplateId, templateName = selectedTemplate?.Name) => {
    if (!templateId) return;
    if (!window.confirm(`Delete template "${templateName || 'selected'}"?`)) return;
    setError('');

    try {
      const response = await fetch(`/api/templates/${templateId}`, {
        method: 'DELETE',
      });

      if (!response.ok) {
        const body = await response.text();
        throw new Error(body || 'Unable to delete template.');
      }

      setSelectedTemplateId((current) => (current === templateId ? null : current));
      if (selectedTemplateId === templateId) {
        setSelectedTemplate(null);
        setFieldMappings([]);
        setIsEditingTemplate(false);
        setValidationReport(null);
        setCsvFileName('');
        setStep(1);
      }
      await loadTemplates();
      setError('Template deleted.');
    } catch (err) {
      setError(err?.message || 'Failed to delete template.');
    }
  };

  const validateCsv = async () => {
    if (!selectedTemplateId || !csvFile) {
      setError('Please select a template and CSV file before validating.');
      return;
    }

    setError('');
    setIsValidatingCsv(true);
    setValidationReport(null);

    try {
      const formData = new FormData();
      formData.append('csvFile', csvFile, csvFile.name);
      const response = await fetch(`/api/templates/${selectedTemplateId}/validate-csv`, {
        method: 'POST',
        body: formData,
      });
      if (!response.ok) {
        const bodyText = await response.text();
        throw new Error(bodyText || 'CSV validation failed.');
      }
      const report = await response.json();
      setValidationReport(report);
      if (report.FlaggedCount > 0) {
        setError(`CSV validation found ${report.FlaggedCount} incomplete records.`);
      }
    } catch (err) {
      setError(err?.message || 'CSV validation failed.');
    } finally {
      setIsValidatingCsv(false);
    }
  };

  const submitBatchJob = async () => {
    if (!selectedTemplateId || !csvFile) {
      setError('Please complete template selection and CSV upload first.');
      return;
    }

    if (outputMode === 'Email' && !emailSubject.trim()) {
      setError('Please provide an email subject for email delivery.');
      return;
    }

    setError('');
    setIsSubmittingBatch(true);

    try {
      const formData = new FormData();
      formData.append('TemplateId', selectedTemplateId.toString());
      formData.append('CsvFile', csvFile, csvFile.name);
      formData.append('OutputMode', outputMode);
      formData.append('ProcessMode', processMode);
      if (outputMode === 'Email') {
        formData.append('EmailSubject', emailSubject);
        formData.append('EmailBody', emailBody);
      }

      const response = await fetch('/api/batchjobs', {
        method: 'POST',
        body: formData,
      });

      if (!response.ok) {
        const bodyText = await response.text();
        throw new Error(bodyText || 'Unable to submit batch job.');
      }

      const result = await response.json();
      setBatchJobId(result.Id);
      setBatchStatus(result);
      setStep(3);
      setPollingEnabled(true);
    } catch (err) {
      setError(err?.message || 'Batch job submission failed.');
    } finally {
      setIsSubmittingBatch(false);
    }
  };

  const buildPreviewPayload = () => {
    if (!selectedTemplateId) return null;

    const sampleRow = validationReport?.ValidRecords?.[0] || {};
    const templateData = {};

    fieldMappings.forEach((field) => {
      let value = '';
      if (field.CsvColumnName) {
        const matchedKey = Object.keys(sampleRow).find(
          (key) => key.toLowerCase() === field.CsvColumnName.toLowerCase(),
        );
        if (matchedKey) {
          value = sampleRow[matchedKey] || '';
        }
      }
      if (!value) {
        value = field.Label || field.FieldName || 'Sample value';
      }
      templateData[field.FieldName] = value;
    });

    return {
      TemplateId: selectedTemplateId,
      RecipientId: 'preview-recipient',
      RecipientName: 'Preview recipient',
      RecipientEmail: 'preview@example.com',
      TemplateData: templateData,
      IncludeDraftWatermark: true,
    };
  };

  const previewTemplate = async (mode) => {
    const payload = buildPreviewPayload();
    if (!payload) {
      setPreviewError('Select a template and save mappings before previewing.');
      return;
    }

    setPreviewError('');
    setIsLoadingPreview(true);
    setPreviewHtml('');

    try {
      const route = mode === 'pdf' ? '/api/letters/preview-pdf' : '/api/letters/preview-html';
      const response = await fetch(route, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (!response.ok) {
        const bodyText = await response.text();
        throw new Error(bodyText || 'Unable to generate preview.');
      }

      if (mode === 'pdf') {
        const blob = await response.blob();
        const url = URL.createObjectURL(blob);
        window.open(url, '_blank');
      } else {
        const html = await response.text();
        setPreviewHtml(html);
      }
    } catch (err) {
      setPreviewError(err?.message || 'Preview failed.');
    } finally {
      setIsLoadingPreview(false);
    }
  };

  const refreshBatchStatus = async () => {
    if (!batchJobId) return;
    try {
      const response = await fetch(`/api/batchjobs/${batchJobId}`);
      if (!response.ok) {
        return;
      }
      const status = await response.json();
      setBatchStatus(status);
      if (status.Status && ['Completed', 'Failed'].includes(status.Status)) {
        setPollingEnabled(false);
      }
    } catch {
    }
  };

  const selectedTemplateName = selectedTemplate?.Name || selectedTemplate?.name || 'No template selected';
  const canContinueToStep2 = selectedTemplateId !== null;
  const canContinueToStep3 = validationReport !== null;

  const currentStepTitle = ['Choose template', 'Upload data & map fields', 'Export, email or preview'][step - 1];

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b border-slate-200 bg-white/95 backdrop-blur-sm">
        <div className="mx-auto flex max-w-7xl flex-col gap-4 px-6 py-5 lg:flex-row lg:items-center lg:justify-between lg:px-8">
          <div>
            <p className="text-xs font-semibold uppercase tracking-[0.24em] text-slate-500">Letter generation wizard</p>
            <h1 className="mt-2 text-3xl font-semibold text-slate-900">3-Step admission letter workflow</h1>
            <p className="mt-1 max-w-2xl text-sm text-slate-600">Create or select a template, validate CSV data, then export or dispatch letters.</p>
          </div>

        </div>
      </header>

      <main className="mx-auto max-w-6xl px-6 py-8 lg:px-8">
        <div className="grid gap-8 lg:grid-cols-[1.2fr_0.8fr]">
          <section className="space-y-6 rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
            <div className="flex items-center justify-between gap-4">
              <div>
                <p className="text-sm font-semibold uppercase tracking-[0.24em] text-slate-500">Step {step} of 3</p>
                <h2 className="mt-2 text-xl font-semibold text-slate-900">{currentStepTitle}</h2>
              </div>
              <div className="flex items-center gap-2 text-sm text-slate-500">
                <span className="inline-flex items-center gap-2 rounded-full border border-slate-200 bg-slate-100 px-3 py-1">{step === 1 ? 'Template' : step === 2 ? 'CSV' : 'Export'}</span>
                <span className="text-slate-400">{selectedTemplateName}</span>
              </div>
            </div>

            {error ? (
              <div className="rounded-2xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">{error}</div>
            ) : null}

            {successMessage ? (
              <div className="rounded-2xl border border-green-200 bg-green-50 p-4 text-sm text-green-700">{successMessage}</div>
            ) : null}

            {step === 1 && (
              <div className="space-y-8">
                <div className="space-y-4">
                  <div className="flex items-center justify-between gap-4 rounded-3xl border border-slate-200 bg-slate-50 p-4">
                    <div>
                      <p className="text-sm font-semibold text-slate-900">Select an existing saved template</p>
                      <p className="mt-1 text-sm text-slate-600">Choose a template with custom field definitions for the wizard.</p>
                    </div>
                    <span className="rounded-full bg-slate-100 px-3 py-1 text-xs uppercase tracking-[0.24em] text-slate-500">{templates.length} templates</span>
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    {templates.length ? templates.map((template) => (
                      <div
                        key={template.Id}
                        className={`group rounded-3xl border p-4 transition ${selectedTemplateId === template.Id ? 'border-slate-900 bg-slate-100' : 'border-slate-200 bg-white hover:border-slate-900 hover:shadow-sm'}`}
                      >
                        <button
                          type="button"
                          onClick={() => loadTemplate(template.Id)}
                          className="w-full text-left"
                        >
                          <div className="flex items-center justify-between gap-3 text-slate-900">
                            <span className="text-base font-semibold">{template.Name}</span>
                            <span className="rounded-full bg-slate-100 px-2 py-1 text-xs font-semibold uppercase tracking-[0.24em] text-slate-500">{template.ProgramType}</span>
                          </div>
                          <p className="mt-2 text-sm text-slate-600">{template.Description || 'No description available.'}</p>
                          <div className="mt-4 flex flex-wrap gap-2 text-xs text-slate-500">
                            <span>{template.TemplateFields?.length ?? 0} fields</span>
                            <span>Updated {new Date(template.LastModified).toLocaleDateString()}</span>
                          </div>
                        </button>
                        <div className="mt-4 flex justify-end">
                          <button
                            type="button"
                            onClick={(event) => {
                              event.stopPropagation();
                              deleteTemplate(template.Id, template.Name);
                            }}
                            className="inline-flex items-center gap-2 rounded-full border border-rose-200 bg-rose-50 px-3 py-2 text-xs font-semibold text-rose-700 transition hover:bg-rose-100"
                          >
                            <Trash2 size={14} /> Delete
                          </button>
                        </div>
                      </div>
                    )) : (
                      <div className="rounded-3xl border border-dashed border-slate-300 bg-slate-50 p-6 text-center text-slate-600">
                        No saved templates found. Upload a PDF template to begin.
                      </div>
                    )}
                  </div>
                </div>

                <div className="rounded-3xl border border-slate-200 bg-slate-50 p-6">
                    <div className="mb-4 flex items-center gap-3 text-slate-900">
                      <UploadCloud size={20} />
                      <div>
                        <p className="font-semibold">Upload a new PDF template</p>
                        <p className="text-sm text-slate-600">Upload a PDF template. You will define custom fields during the CSV mapping step.</p>
                      </div>
                    </div>

                    <div className="grid gap-4 sm:grid-cols-2">
                      <label className="space-y-2 text-sm text-slate-700">
                        Template name
                        <input
                          value={templateUpload.name}
                          onChange={(event) => setTemplateUpload((current) => ({ ...current, name: event.target.value }))}
                          className="w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                          placeholder="Admissions offer 2026"
                        />
                      </label>

                      <label className="space-y-2 text-sm text-slate-700">
                        Program type
                        <input
                          value={templateUpload.programType}
                          onChange={(event) => setTemplateUpload((current) => ({ ...current, programType: event.target.value }))}
                          className="w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                        />
                      </label>
                    </div>

                    <label className="mt-4 block text-sm text-slate-700">
                      Description
                      <textarea
                        value={templateUpload.description}
                        onChange={(event) => setTemplateUpload((current) => ({ ...current, description: event.target.value }))}
                        className="mt-2 w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                        rows={3}
                        placeholder="A template for acceptance letters."
                      />
                    </label>

                    <div className="mt-4 flex flex-wrap items-center gap-3">
                      <label className="inline-flex cursor-pointer items-center gap-3 rounded-2xl border border-slate-200 bg-white px-4 py-3 shadow-sm hover:border-slate-900 transition">
                        <input
                          type="file"
                          accept="application/pdf"
                          onChange={(event) => {
                            const next = event.target.files?.[0] ?? null;
                            console.log('File selected:', next);
                            console.log('File name:', next?.name);
                            console.log('File size:', next?.size);
                            console.log('File type:', next?.type);
                            setTemplateFile(next);
                          }}
                          className="hidden"
                        />
                        <UploadCloud size={18} className="text-slate-600" />
                        <span className="text-sm text-slate-600">
                          {templateFile ? 'Change PDF file' : 'Select PDF file'}
                        </span>
                      </label>
                      <span className={`text-sm ${templateFile ? 'text-green-600 font-medium' : 'text-slate-500'}`}>
                        {templateFile ? `✓ ${templateFile.name} (${(templateFile.size / 1024).toFixed(1)} KB)` : 'No file chosen yet.'}
                      </span>
                    </div>

                    <button
                      type="button"
                      disabled={isUploadingTemplate || !templateUpload.name.trim() || !templateFile}
                      onClick={createTemplateFromUpload}
                      className="mt-6 inline-flex items-center gap-2 rounded-3xl bg-slate-900 px-5 py-3 text-sm font-semibold text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-400 disabled:opacity-50"
                    >
                      <FileUp size={16} />
                      {isUploadingTemplate ? (
                        <>
                          <div className="h-4 w-4 animate-spin rounded-full border-2 border-white border-t-transparent" />
                          Uploading template…
                        </>
                      ) : (
                        'Upload template and continue'
                      )}
                    </button>
                  </div>
              </div>
            )}

            {step === 2 && (
              <div className="space-y-8">
                <div className="rounded-3xl border border-slate-200 bg-slate-50 p-6">
                  <div className="flex flex-wrap items-center justify-between gap-4">
                    <div>
                      <p className="text-sm font-semibold text-slate-900">Selected template</p>
                      <p className="mt-1 text-sm text-slate-600">{selectedTemplateName}</p>
                    </div>
                    <button
                      type="button"
                      onClick={() => setStep(1)}
                      className="rounded-full border border-slate-200 bg-white px-4 py-2 text-sm text-slate-700 transition hover:border-slate-900"
                    >
                      Change template
                    </button>
                  </div>
                </div>

                <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                  <div className="mb-4 flex items-center justify-between gap-3 text-slate-900">
                    <div className="flex items-center gap-3">
                      <ShieldCheck size={20} />
                      <div>
                        <p className="font-semibold">Map CSV columns to template fields</p>
                        <p className="text-sm text-slate-600">Save the field mapping the server will use for validation and letter generation.</p>
                      </div>
                    </div>
                    <button
                      type="button"
                      onClick={() => setIsFieldModalOpen(true)}
                      className="inline-flex items-center gap-2 rounded-full border border-slate-200 bg-white px-4 py-2 text-sm text-slate-700 transition hover:border-slate-900 hover:bg-slate-50"
                    >
                      <Edit3 size={16} />
                      Create Custom Fields
                    </button>
                  </div>

                  <div className="space-y-4">
                    {fieldMappings.map((field, index) => (
                      <div key={field.FieldId > 0 ? field.FieldId : index} className="grid gap-3 rounded-3xl border border-slate-200 bg-slate-50 p-4 sm:grid-cols-[1.3fr_1fr_0.8fr] lg:grid-cols-[1.2fr_1fr_0.8fr_0.5fr]">
                        <div>
                          <p className="text-sm font-semibold text-slate-900">{field.Label}</p>
                          <p className="text-sm text-slate-500">Field name: {field.FieldName}</p>
                        </div>
                        <label className="space-y-2 text-sm text-slate-700">
                          CSV column
                          <input
                            value={field.CsvColumnName}
                            onChange={(event) => {
                              const value = event.target.value;
                              setFieldMappings((current) => current.map((item) => item.FieldId === field.FieldId ? { ...item, CsvColumnName: value } : item));
                            }}
                            className="w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                            placeholder="Header name in CSV"
                          />
                        </label>
                        <label className="inline-flex items-center gap-2 text-sm text-slate-700">
                          <input
                            type="checkbox"
                            checked={field.IsRequired}
                            onChange={(event) => {
                              const checked = event.target.checked;
                              setFieldMappings((current) => current.map((item) => item.FieldId === field.FieldId ? { ...item, IsRequired: checked } : item));
                            }}
                            className="h-4 w-4 rounded border-slate-300 text-slate-900"
                          />
                          Required
                        </label>
                      </div>
                    ))}
                  </div>

                  <button
                    type="button"
                    onClick={saveFieldMappings}
                    disabled={isSavingMappings}
                    className="mt-6 inline-flex items-center gap-2 rounded-3xl bg-slate-900 px-5 py-3 text-sm font-semibold text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-400"
                  >
                    <ShieldCheck size={16} />
                    {isSavingMappings ? 'Saving mapping…' : 'Save field mappings'}
                  </button>
                </div>

                <div className="rounded-3xl border border-slate-200 bg-slate-50 p-6">
                  <div className="flex flex-wrap items-center justify-between gap-4">
                    <div>
                      <p className="text-sm font-semibold text-slate-900">CSV data upload</p>
                      <p className="mt-1 text-sm text-slate-600">Upload the CSV file that contains your letter recipient data.</p>
                    </div>
                    <span className="rounded-full bg-white px-3 py-1 text-xs uppercase tracking-[0.24em] text-slate-500">{csvFileName || 'No file selected'}</span>
                  </div>

                  <div className="mt-4 flex flex-wrap items-center gap-3">
                    <label className="inline-flex cursor-pointer items-center gap-3 rounded-2xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
                      <input
                        type="file"
                        accept="text/csv,application/vnd.ms-excel,text/plain"
                        onChange={(event) => {
                          const next = event.target.files?.[0] ?? null;
                          setCsvFile(next);
                          setCsvFileName(next?.name || '');
                          setValidationReport(null);
                        }}
                      />
                      <span className="text-sm text-slate-600">Choose CSV</span>
                    </label>
                    <button
                      type="button"
                      disabled={!csvFile || isValidatingCsv}
                      onClick={validateCsv}
                      className="rounded-3xl bg-slate-900 px-5 py-3 text-sm font-semibold text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-400"
                    >
                      <ShieldCheck size={16} /> Validate CSV
                    </button>
                  </div>

                  {validationReport && (
                    <div className="mt-6 space-y-4 rounded-3xl border border-slate-200 bg-white p-5">
                      <div className="grid gap-4 sm:grid-cols-3">
                        <div className="rounded-3xl bg-slate-50 p-4 text-sm text-slate-700">
                          <p className="text-xs uppercase tracking-[0.24em] text-slate-500">Total records</p>
                          <p className="mt-2 text-2xl font-semibold text-slate-900">{validationReport.TotalRecords}</p>
                        </div>
                        <div className="rounded-3xl bg-emerald-50 p-4 text-sm text-emerald-700">
                          <p className="text-xs uppercase tracking-[0.24em]">Valid</p>
                          <p className="mt-2 text-2xl font-semibold">{validationReport.ValidCount}</p>
                        </div>
                        <div className="rounded-3xl bg-amber-50 p-4 text-sm text-amber-700">
                          <p className="text-xs uppercase tracking-[0.24em]">Flagged</p>
                          <p className="mt-2 text-2xl font-semibold">{validationReport.FlaggedCount}</p>
                        </div>
                      </div>

                      {validationReport.FlaggedRecords?.length > 0 && (
                        <div className="rounded-3xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
                          {validationReport.FlaggedRecords.map((record, index) => (
                            <div key={index} className="mb-3">
                              <p className="font-semibold">Row {record.RowIndex + 1}</p>
                              <p className="text-slate-700">Missing: {record.MissingFields.join(', ')}</p>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  )}
                </div>
              </div>
            )}

            {step === 3 && (
              <div className="space-y-8">
                <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                  <div className="flex flex-wrap items-center gap-4">
                    <div>
                      <p className="text-sm font-semibold text-slate-900">Export options</p>
                      <p className="mt-1 text-sm text-slate-600">Choose how the batch should be processed and delivered.</p>
                    </div>
                  </div>

                  <div className="mt-6 grid gap-4 sm:grid-cols-2">
                    {OUTPUT_MODES.map((option) => (
                      <button
                        type="button"
                        key={option.value}
                        onClick={() => setOutputMode(option.value)}
                        className={`rounded-3xl border px-4 py-4 text-left transition ${outputMode === option.value ? 'border-slate-900 bg-slate-100' : 'border-slate-200 bg-white hover:border-slate-900'}`}
                      >
                        <div className="flex items-center gap-3 text-slate-900">
                          {option.value === 'Print' ? <Printer size={18} /> : <Mail size={18} />}
                          <div>
                            <p className="font-semibold">{option.label}</p>
                          </div>
                        </div>
                      </button>
                    ))}
                  </div>

                  <div className="mt-6 grid gap-4 sm:grid-cols-2">
                    {PROCESS_MODES.map((mode) => (
                      <button
                        type="button"
                        key={mode.value}
                        onClick={() => setProcessMode(mode.value)}
                        className={`rounded-3xl border px-4 py-4 text-left transition ${processMode === mode.value ? 'border-slate-900 bg-slate-100' : 'border-slate-200 bg-white hover:border-slate-900'}`}
                      >
                        <p className="font-semibold text-slate-900">{mode.label}</p>
                      </button>
                    ))}
                  </div>

                  {outputMode === 'Email' && (
                    <div className="mt-6 space-y-4 rounded-3xl border border-slate-200 bg-slate-50 p-4">
                      <label className="block text-sm text-slate-700">
                        Email subject
                        <input
                          value={emailSubject}
                          onChange={(event) => setEmailSubject(event.target.value)}
                          className="mt-2 w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                        />
                      </label>
                      <label className="block text-sm text-slate-700">
                        Email body
                        <textarea
                          value={emailBody}
                          onChange={(event) => setEmailBody(event.target.value)}
                          className="mt-2 w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                          rows={5}
                        />
                      </label>
                    </div>
                  )}
                </div>

                <div className="rounded-3xl border border-slate-200 bg-slate-50 p-6">
                  <div className="flex items-center justify-between gap-4">
                    <div>
                      <p className="text-sm font-semibold text-slate-900">Batch job status</p>
                      <p className="mt-1 text-sm text-slate-600">Submit the batch and monitor progress until completion.</p>
                    </div>
                    <span className="rounded-full bg-slate-100 px-3 py-1 text-xs uppercase tracking-[0.24em] text-slate-500">{batchStatus?.Status || 'Waiting'}</span>
                  </div>

                  <div className="mt-6 space-y-4">
                    <button
                      type="button"
                      disabled={isSubmittingBatch}
                      onClick={submitBatchJob}
                      className="inline-flex items-center gap-2 rounded-3xl bg-slate-900 px-5 py-3 text-sm font-semibold text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-400"
                    >
                      <Sparkles size={16} />
                      {isSubmittingBatch ? 'Submitting job…' : 'Create batch job'}
                    </button>

                    <div className="grid gap-4 sm:grid-cols-2">
                      <button
                        type="button"
                        disabled={isLoadingPreview || !selectedTemplateId}
                        onClick={() => previewTemplate('html')}
                        className="inline-flex w-full items-center justify-center gap-2 rounded-3xl border border-slate-200 bg-white px-4 py-3 text-sm font-semibold text-slate-900 transition hover:border-slate-900 disabled:cursor-not-allowed disabled:opacity-50"
                      >
                        Preview HTML
                      </button>
                      <button
                        type="button"
                        disabled={isLoadingPreview || !selectedTemplateId}
                        onClick={() => previewTemplate('pdf')}
                        className="inline-flex w-full items-center justify-center gap-2 rounded-3xl border border-slate-200 bg-white px-4 py-3 text-sm font-semibold text-slate-900 transition hover:border-slate-900 disabled:cursor-not-allowed disabled:opacity-50"
                      >
                        Preview PDF
                      </button>
                    </div>

                    {previewError ? (
                      <div className="rounded-3xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700">{previewError}</div>
                    ) : null}

                    {previewHtml ? (
                      <div className="rounded-3xl border border-slate-200 bg-slate-50 p-4">
                        <div className="mb-3 flex items-center justify-between gap-3">
                          <p className="text-sm font-semibold text-slate-900">Live HTML preview</p>
                          <span className="rounded-full bg-slate-100 px-2 py-1 text-xs uppercase tracking-[0.24em] text-slate-500">Draft</span>
                        </div>
                        <iframe
                          title="Template preview"
                          srcDoc={previewHtml}
                          className="h-[420px] w-full rounded-3xl border border-slate-200 bg-white"
                        />
                      </div>
                    ) : null}

                    {batchStatus && (
                      <div className="rounded-3xl border border-slate-200 bg-white p-4 text-sm text-slate-700">
                        <div className="flex items-center justify-between gap-3">
                          <div>
                            <p className="text-xs uppercase tracking-[0.24em] text-slate-500">Batch status</p>
                            <p className="mt-1 text-lg font-semibold text-slate-900">{batchStatus.Status}</p>
                          </div>
                          <span className="rounded-full bg-slate-100 px-3 py-1 text-xs uppercase tracking-[0.24em] text-slate-500">
                            {batchStatus.OutputMode}
                          </span>
                        </div>

                        <div className="mt-4 rounded-3xl bg-slate-50 p-4">
                          <div className="mb-3 flex items-center justify-between gap-4 text-xs uppercase tracking-[0.24em] text-slate-500">
                            <span>Progress</span>
                            <span>{batchStatus.TotalRecords > 0 ? `${Math.min(100, Math.round(((batchStatus.CompletedRecords + batchStatus.FailedRecords) / batchStatus.TotalRecords) * 100))}%` : '0%'}</span>
                          </div>
                          <div className="h-2 overflow-hidden rounded-full bg-slate-200">
                            <div
                              className="h-full rounded-full bg-slate-900 transition-all duration-300"
                              style={{ width: `${batchStatus.TotalRecords > 0 ? Math.min(100, Math.round(((batchStatus.CompletedRecords + batchStatus.FailedRecords) / batchStatus.TotalRecords) * 100)) : 0}%` }}
                            />
                          </div>
                        </div>

                        <div className="mt-4 grid gap-3 sm:grid-cols-2">
                          <div className="rounded-3xl bg-slate-50 p-3">
                            <p className="text-xs uppercase tracking-[0.24em] text-slate-500">Completed</p>
                            <p className="mt-1 text-lg font-semibold text-slate-900">{batchStatus.CompletedRecords}</p>
                          </div>
                          <div className="rounded-3xl bg-amber-50 p-3 text-amber-800">
                            <p className="text-xs uppercase tracking-[0.24em]">Failed</p>
                            <p className="mt-1 text-lg font-semibold">{batchStatus.FailedRecords}</p>
                          </div>
                        </div>

                        <div className="mt-4 text-sm text-slate-600">
                          <p>Total records: {batchStatus.TotalRecords}</p>
                          {batchStatus.ResultLocation ? (
                            <p className="mt-2">
                              Result: <a href={batchStatus.ResultLocation} target="_blank" rel="noreferrer" className="font-semibold text-slate-900 underline">Open output</a>
                            </p>
                          ) : null}
                          {batchStatus.ErrorDetails ? (
                            <p className="mt-2 text-rose-700">Error details: {batchStatus.ErrorDetails}</p>
                          ) : null}
                        </div>
                      </div>
                    )}
                  </div>
                </div>
              </div>
            )}
          </section>

          <aside className="space-y-6 rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
            <div className="rounded-3xl border border-slate-200 bg-white p-5">
              <p className="text-sm font-semibold text-slate-900">Selected template</p>
              <p className="mt-2 text-sm text-slate-600">{selectedTemplateName}</p>
              <p className="mt-3 text-sm text-slate-500">{(selectedTemplate?.TemplateFields ?? selectedTemplate?.templateFields ?? []).length} fields configured.</p>
            </div>

            {selectedTemplateId ? (
              <div className="rounded-3xl border border-slate-200 bg-slate-50 p-5">
                <div className="flex items-center justify-between gap-3">
                  <p className="text-sm font-semibold text-slate-900">Template actions</p>
                  <div className="flex items-center gap-2">
                    <button
                      type="button"
                      onClick={() => setIsEditingTemplate((current) => !current)}
                      className="rounded-full border border-slate-200 bg-white px-3 py-2 text-xs font-semibold text-slate-700 transition hover:border-slate-900"
                    >
                      {isEditingTemplate ? 'Cancel edit' : 'Edit template'}
                    </button>
                    <button
                      type="button"
                      onClick={deleteTemplate}
                      className="rounded-full border border-rose-200 bg-rose-50 px-3 py-2 text-xs font-semibold text-rose-700 transition hover:bg-rose-100"
                    >
                      Delete
                    </button>
                  </div>
                </div>

                {isEditingTemplate ? (
                  <div className="mt-4 space-y-4">
                    <label className="block text-sm text-slate-700">
                      Template name
                      <input
                        value={templateEditDraft.name}
                        onChange={(event) => setTemplateEditDraft((current) => ({ ...current, name: event.target.value }))}
                        className="mt-2 w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                      />
                    </label>
                    <label className="block text-sm text-slate-700">
                      Program type
                      <input
                        value={templateEditDraft.programType}
                        onChange={(event) => setTemplateEditDraft((current) => ({ ...current, programType: event.target.value }))}
                        className="mt-2 w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                      />
                    </label>
                    <label className="block text-sm text-slate-700">
                      Description
                      <textarea
                        value={templateEditDraft.description}
                        onChange={(event) => setTemplateEditDraft((current) => ({ ...current, description: event.target.value }))}
                        className="mt-2 w-full rounded-2xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm outline-none focus:border-slate-900"
                        rows={3}
                      />
                    </label>
                    <button
                      type="button"
                      onClick={saveTemplateUpdate}
                      className="inline-flex w-full items-center justify-center rounded-3xl bg-slate-900 px-4 py-3 text-sm font-semibold text-white transition hover:bg-slate-800"
                    >
                      Save template update
                    </button>
                  </div>
                ) : (
                  <div className="mt-4 text-sm text-slate-600">
                    Use edit mode to update the template name, description, or program type.
                  </div>
                )}
              </div>
            ) : null }

            <div className="flex items-center justify-between gap-3">
              <button
                type="button"
                disabled={step === 1}
                onClick={() => setStep((current) => Math.max(1, current - 1))}
                className="inline-flex items-center gap-2 rounded-3xl border border-slate-200 bg-white px-4 py-3 text-sm font-semibold text-slate-700 transition hover:border-slate-900 disabled:cursor-not-allowed disabled:opacity-50"
              >
                <ChevronLeft size={16} /> Previous
              </button>
              <button
                type="button"
                disabled={step === 3 || (step === 1 && !canContinueToStep2) || (step === 2 && !canContinueToStep3)}
                onClick={() => setStep((current) => Math.min(3, current + 1))}
                className="inline-flex items-center gap-2 rounded-3xl bg-slate-900 px-4 py-3 text-sm font-semibold text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-50"
              >
                Next <ChevronRight size={16} />
              </button>
            </div>
          </aside>
        </div>
      </main>

      <FieldCreationModal
        isOpen={isFieldModalOpen}
        onClose={() => setIsFieldModalOpen(false)}
        pdfUrl={selectedTemplate?.PdfUrl || ''}
        templateId={selectedTemplateId}
        existingFields={customFields}
        onFieldCreated={(field) => {
          setCustomFields([...customFields, field]);
          setFieldMappings([...fieldMappings, {
            FieldId: field.id,
            FieldName: field.fieldName,
            Label: field.label,
            FieldType: field.fieldType,
            IsRequired: field.isRequired,
            CsvColumnName: field.csvColumnName || '',
          }]);
        }}
        onFieldDeleted={(fieldId) => {
          setCustomFields(customFields.filter(f => f.id !== fieldId));
          setFieldMappings(fieldMappings.filter(f => f.FieldId !== fieldId));
        }}
      />
    </div>
  );
}
