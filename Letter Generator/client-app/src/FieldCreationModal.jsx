import { useState } from 'react';
import { X, Plus, Trash2 } from 'lucide-react';
import PdfFieldSelector from './PdfFieldSelector';

export default function FieldCreationModal({ 
  isOpen, 
  onClose, 
  pdfUrl, 
  templateId, 
  existingFields = [],
  onFieldCreated,
  onFieldDeleted
}) {
  const [selectedRegion, setSelectedRegion] = useState(null);
  const [fieldName, setFieldName] = useState('');
  const [fieldLabel, setFieldLabel] = useState('');
  const [fieldType, setFieldType] = useState('Text');
  const [isRequired, setIsRequired] = useState(false);
  const [csvColumnName, setCsvColumnName] = useState('');
  const [fields, setFields] = useState(existingFields);

  if (!isOpen) return null;

  const handleFieldSelected = (region) => {
    setSelectedRegion(region);
    // Auto-generate field name based on coordinates
    setFieldName(`field_${region.page}_${Math.round(region.x)}_${Math.round(region.y)}`);
    setFieldLabel(`Field ${fields.length + 1}`);
    setCsvColumnName('');
  };

  const handleCreateField = async () => {
    if (!selectedRegion || !fieldName.trim()) {
      alert('Please select a region and provide a field name');
      return;
    }

    const newField = {
      fieldName: fieldName.trim(),
      label: fieldLabel.trim() || fieldName.trim(),
      fieldType,
      pageNumber: selectedRegion.page,
      x: selectedRegion.x,
      y: selectedRegion.y,
      width: selectedRegion.width,
      height: selectedRegion.height,
      fontSize: 12,
      fontFamily: 'Helvetica',
      textAlignment: 'left',
      isRequired,
      csvColumnName: csvColumnName.trim() || null,
      displayOrder: fields.length + 1
    };

    try {
      const response = await fetch(`/api/templates/${templateId}/customfields`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(newField)
      });

      if (!response.ok) throw new Error('Failed to create field');

      const createdField = await response.json();
      setFields([...fields, createdField]);
      onFieldCreated(createdField);
      
      // Reset form
      setSelectedRegion(null);
      setFieldName('');
      setFieldLabel('');
      setCsvColumnName('');
    } catch (error) {
      alert('Error creating field: ' + error.message);
    }
  };

  const handleDeleteField = async (fieldId) => {
    if (!confirm('Are you sure you want to delete this field?')) return;

    try {
      const response = await fetch(`/api/templates/${templateId}/customfields/${fieldId}`, {
        method: 'DELETE'
      });

      if (!response.ok) throw new Error('Failed to delete field');

      setFields(fields.filter(f => f.id !== fieldId));
      onFieldDeleted(fieldId);
    } catch (error) {
      alert('Error deleting field: ' + error.message);
    }
  };

  const handleCancelSelection = () => {
    setSelectedRegion(null);
    setFieldName('');
    setFieldLabel('');
    setCsvColumnName('');
  };

  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4">
      <div className="bg-white rounded-2xl shadow-xl max-w-6xl w-full max-h-[90vh] overflow-hidden flex flex-col">
        <div className="flex items-center justify-between p-4 border-b">
          <h2 className="text-xl font-semibold">Create Custom Fields</h2>
          <button
            onClick={onClose}
            className="p-2 hover:bg-slate-100 rounded-full"
          >
            <X size={20} />
          </button>
        </div>

        <div className="flex-1 overflow-y-auto p-4">
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            {/* PDF Viewer */}
            <div className="space-y-4">
              <h3 className="font-semibold text-slate-900">PDF Template</h3>
              <div className="border border-slate-200 rounded-lg bg-slate-50">
                <PdfFieldSelector
                  pdfUrl={pdfUrl}
                  onRegionSelected={handleFieldSelected}
                />
              </div>
            </div>

            {/* Field Configuration */}
            <div className="space-y-4">
              <h3 className="font-semibold text-slate-900">Field Configuration</h3>
              
              {selectedRegion ? (
                <div className="border border-green-200 rounded-lg p-4 bg-green-50 space-y-4">
                  <div className="flex items-center justify-between">
                    <h4 className="font-medium text-green-800">New Field Selection</h4>
                    <button
                      onClick={handleCancelSelection}
                      className="text-sm text-slate-600 hover:text-slate-800"
                    >
                      Cancel
                    </button>
                  </div>
                  
                  <div className="grid grid-cols-2 gap-4 text-sm text-slate-600">
                    <div>Page: {selectedRegion.page}</div>
                    <div>X: {Math.round(selectedRegion.x)}</div>
                    <div>Y: {Math.round(selectedRegion.y)}</div>
                    <div>Size: {Math.round(selectedRegion.width)}×{Math.round(selectedRegion.height)}</div>
                  </div>

                  <div className="space-y-3">
                    <div>
                      <label className="block text-sm font-medium text-slate-700 mb-1">
                        Field Name *
                      </label>
                      <input
                        type="text"
                        value={fieldName}
                        onChange={(e) => setFieldName(e.target.value)}
                        className="w-full px-3 py-2 border border-slate-300 rounded-lg focus:ring-2 focus:ring-slate-500 focus:border-slate-500"
                        placeholder="e.g., student_name"
                      />
                    </div>

                    <div>
                      <label className="block text-sm font-medium text-slate-700 mb-1">
                        Label
                      </label>
                      <input
                        type="text"
                        value={fieldLabel}
                        onChange={(e) => setFieldLabel(e.target.value)}
                        className="w-full px-3 py-2 border border-slate-300 rounded-lg focus:ring-2 focus:ring-slate-500 focus:border-slate-500"
                        placeholder="e.g., Student Name"
                      />
                    </div>

                    <div>
                      <label className="block text-sm font-medium text-slate-700 mb-1">
                        Field Type
                      </label>
                      <select
                        value={fieldType}
                        onChange={(e) => setFieldType(e.target.value)}
                        className="w-full px-3 py-2 border border-slate-300 rounded-lg focus:ring-2 focus:ring-slate-500 focus:border-slate-500"
                      >
                        <option value="Text">Text</option>
                        <option value="Date">Date</option>
                        <option value="Number">Number</option>
                        <option value="Email">Email</option>
                      </select>
                    </div>

                    <div>
                      <label className="block text-sm font-medium text-slate-700 mb-1">
                        CSV Column Name (optional)
                      </label>
                      <input
                        type="text"
                        value={csvColumnName}
                        onChange={(e) => setCsvColumnName(e.target.value)}
                        className="w-full px-3 py-2 border border-slate-300 rounded-lg focus:ring-2 focus:ring-slate-500 focus:border-slate-500"
                        placeholder="e.g., StudentName"
                      />
                    </div>

                    <div className="flex items-center gap-2">
                      <input
                        type="checkbox"
                        id="required"
                        checked={isRequired}
                        onChange={(e) => setIsRequired(e.target.checked)}
                        className="rounded border-slate-300 text-slate-600 focus:ring-slate-500"
                      />
                      <label htmlFor="required" className="text-sm text-slate-700">
                        Required field
                      </label>
                    </div>

                    <button
                      onClick={handleCreateField}
                      className="w-full bg-green-600 text-white py-2 px-4 rounded-lg hover:bg-green-700 transition flex items-center justify-center gap-2"
                    >
                      <Plus size={16} />
                      Create Field
                    </button>
                  </div>
                </div>
              ) : (
                <div className="border border-slate-200 rounded-lg p-6 bg-slate-50 text-center">
                  <p className="text-slate-600">
                    Select a region on the PDF to create a new field
                  </p>
                </div>
              )}

              {/* Existing Fields List */}
              {fields.length > 0 && (
                <div className="space-y-2">
                  <h4 className="font-medium text-slate-900">Created Fields ({fields.length})</h4>
                  <div className="space-y-2 max-h-48 overflow-y-auto">
                    {fields.map((field) => (
                      <div
                        key={field.id}
                        className="flex items-center justify-between p-3 bg-slate-50 rounded-lg border border-slate-200"
                      >
                        <div className="flex-1">
                          <div className="font-medium text-slate-900">{field.fieldName}</div>
                          <div className="text-sm text-slate-600">
                            {field.label} • Page {field.pageNumber} • {field.fieldType}
                          </div>
                        </div>
                        <button
                          onClick={() => handleDeleteField(field.id)}
                          className="p-2 text-red-600 hover:bg-red-50 rounded-lg"
                        >
                          <Trash2 size={16} />
                        </button>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>

        <div className="flex justify-end gap-3 p-4 border-t">
          <button
            onClick={onClose}
            className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-100 transition"
          >
            Close
          </button>
        </div>
      </div>
    </div>
  );
}