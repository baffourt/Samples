import { useState, useRef, useCallback } from 'react';
import { Document, Page, pdfjs } from 'react-pdf';

pdfjs.GlobalWorkerOptions.workerSrc = `//unpkg.com/pdfjs-dist@${pdfjs.version}/build/pdf.worker.min.mjs`;

export default function PdfFieldSelector({ pdfUrl, onFieldSelected, existingFields = [] }) {
  const [numPages, setNumPages] = useState(null);
  const [currentPage, setCurrentPage] = useState(1);
  const [scale, setScale] = useState(1.0);
  const [selection, setSelection] = useState(null);
  const [isSelecting, setIsSelecting] = useState(false);
  const [selectionStart, setSelectionStart] = useState(null);
  const containerRef = useRef(null);

  const onDocumentLoadSuccess = useCallback(({ numPages }) => {
    setNumPages(numPages);
  }, []);

  const handleMouseDown = (e) => {
    if (e.button !== 0) return; // Only left click
    const rect = e.currentTarget.getBoundingClientRect();
    const x = e.clientX - rect.left;
    const y = e.clientY - rect.top;
    
    setIsSelecting(true);
    setSelectionStart({ x, y, page: currentPage });
    setSelection({ x, y, width: 0, height: 0, page: currentPage });
  };

  const handleMouseMove = (e) => {
    if (!isSelecting || !selectionStart) return;
    
    const rect = e.currentTarget.getBoundingClientRect();
    const x = e.clientX - rect.left;
    const y = e.clientY - rect.top;
    
    const width = x - selectionStart.x;
    const height = y - selectionStart.y;
    
    setSelection({
      x: width > 0 ? selectionStart.x : x,
      y: height > 0 ? selectionStart.y : y,
      width: Math.abs(width),
      height: Math.abs(height),
      page: currentPage
    });
  };

  const handleMouseUp = () => {
    if (!isSelecting || !selection || selection.width < 5 || selection.height < 5) {
      setIsSelecting(false);
      setSelection(null);
      setSelectionStart(null);
      return;
    }
    
    setIsSelecting(false);
    // Convert screen coordinates to PDF coordinates
    const pdfCoordinates = convertToPdfCoordinates(selection, scale);
    onFieldSelected(pdfCoordinates);
    setSelection(null);
    setSelectionStart(null);
  };

  const convertToPdfCoordinates = (screenCoords, currentScale) => {
    // PDF coordinates typically start from bottom-left, screen from top-left
    // This is a simplified conversion - you may need to adjust based on actual PDF dimensions
    return {
      page: screenCoords.page,
      x: screenCoords.x / currentScale,
      y: screenCoords.y / currentScale, // May need to flip Y coordinate
      width: screenCoords.width / currentScale,
      height: screenCoords.height / currentScale
    };
  };

  const convertToScreenCoordinates = (pdfCoords, currentScale) => {
    return {
      x: pdfCoords.x * currentScale,
      y: pdfCoords.y * currentScale, // May need to flip Y coordinate
      width: pdfCoords.width * currentScale,
      height: pdfCoords.height * currentScale
    };
  };

  const cancelSelection = () => {
    setIsSelecting(false);
    setSelection(null);
    setSelectionStart(null);
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-2">
          <button
            onClick={() => setCurrentPage(p => Math.max(1, p - 1))}
            disabled={currentPage <= 1}
            className="px-3 py-1 rounded border border-slate-300 disabled:opacity-50 hover:bg-slate-100"
          >
            Previous
          </button>
          <span className="text-sm">
            Page {currentPage} of {numPages}
          </span>
          <button
            onClick={() => setCurrentPage(p => Math.min(numPages || 1, p + 1))}
            disabled={currentPage >= (numPages || 1)}
            className="px-3 py-1 rounded border border-slate-300 disabled:opacity-50 hover:bg-slate-100"
          >
            Next
          </button>
        </div>
        
        <div className="flex items-center gap-2">
          <button
            onClick={() => setScale(s => Math.max(0.5, s - 0.25))}
            className="px-3 py-1 rounded border border-slate-300 hover:bg-slate-100"
          >
            Zoom Out
          </button>
          <span className="text-sm">{Math.round(scale * 100)}%</span>
          <button
            onClick={() => setScale(s => Math.min(3, s + 0.25))}
            className="px-3 py-1 rounded border border-slate-300 hover:bg-slate-100"
          >
            Zoom In
          </button>
        </div>
      </div>

      <div 
        ref={containerRef}
        className="relative border border-slate-300 bg-slate-100"
        style={{ minHeight: '600px' }}
      >
        <Document
          file={pdfUrl}
          onLoadSuccess={onDocumentLoadSuccess}
          loading={<div className="flex items-center justify-center h-96">Loading PDF...</div>}
          error={<div className="flex items-center justify-center h-96 text-red-600">Error loading PDF</div>}
        >
          <div 
            onMouseDown={handleMouseDown}
            onMouseMove={handleMouseMove}
            onMouseUp={handleMouseUp}
            onMouseLeave={cancelSelection}
            className="relative cursor-crosshair"
            style={{ userSelect: 'none' }}
          >
            <Page 
              pageNumber={currentPage} 
              scale={scale}
              renderTextLayer={false}
              renderAnnotationLayer={false}
            />
            
            {/* Render existing fields */}
            {existingFields
              .filter(field => field.page === currentPage)
              .map((field, index) => {
                const screenCoords = convertToScreenCoordinates(field, scale);
                return (
                  <div
                    key={`existing-${index}`}
                    className="absolute border-2 border-blue-500 bg-blue-500/20 pointer-events-none"
                    style={{
                      left: screenCoords.x,
                      top: screenCoords.y,
                      width: screenCoords.width,
                      height: screenCoords.height,
                    }}
                  >
                    <span className="absolute -top-6 left-0 bg-blue-500 text-white text-xs px-1 rounded">
                      {field.fieldName}
                    </span>
                  </div>
                );
              })}
            
            {/* Render current selection */}
            {selection && (
              <div
                className="absolute border-2 border-dashed border-green-500 bg-green-500/20 pointer-events-none"
                style={{
                  left: selection.x,
                  top: selection.y,
                  width: selection.width,
                  height: selection.height,
                }}
              >
                <span className="absolute -top-6 left-0 bg-green-500 text-white text-xs px-1 rounded">
                  Selection ({Math.round(selection.width)}×{Math.round(selection.height)})
                </span>
              </div>
            )}
          </div>
        </Document>
      </div>

      <div className="text-sm text-slate-600">
        <p className="font-semibold mb-1">Instructions:</p>
        <ul className="list-disc list-inside space-y-1">
          <li>Click and drag to select a region on the PDF</li>
          <li>Selected regions will be converted to fillable fields</li>
          <li>Use navigation buttons to move between pages</li>
          <li>Use zoom controls to adjust the view</li>
        </ul>
      </div>
    </div>
  );
}