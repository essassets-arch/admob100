import React from "react";

interface Props {
  totalItems: number;
  page: number;
  pageSize: number;
  onPageChange: (nextPage: number) => void;
  onPageSizeChange: (nextSize: number) => void;
  pageSizeOptions?: number[];
  itemLabel?: string;
}

export const Pagination: React.FC<Props> = ({
  totalItems,
  page,
  pageSize,
  onPageChange,
  onPageSizeChange,
  pageSizeOptions = [10, 20, 25, 50, 100],
  itemLabel = "items"
}) => {
  const totalPages = Math.max(1, Math.ceil(totalItems / pageSize));
  const safePage = Math.min(Math.max(1, page), totalPages);
  const startIdx = totalItems === 0 ? 0 : (safePage - 1) * pageSize + 1;
  const endIdx = Math.min(totalItems, safePage * pageSize);

  const pageNumbers: number[] = [];
  const windowStart = Math.max(1, safePage - 2);
  const windowEnd = Math.min(totalPages, safePage + 2);
  for (let p = windowStart; p <= windowEnd; p++) pageNumbers.push(p);

  return (
    <div className="pagination-bar">
      <div className="pagination-info">
        Showing <strong>{startIdx}–{endIdx}</strong> of <strong>{totalItems}</strong> {itemLabel} (Page {safePage} of {totalPages})
      </div>

      <div className="pagination-controls">
        <label style={{ fontSize: 13, color: "var(--muted)", marginRight: 6 }}>
          Per page:{" "}
          <select
            className="select"
            style={{ padding: "5px 8px", fontSize: 13 }}
            value={pageSize}
            onChange={(e) => {
              onPageSizeChange(Number(e.target.value));
              onPageChange(1);
            }}
          >
            {pageSizeOptions.map((opt) => (
              <option key={opt} value={opt}>
                {opt >= totalItems && opt >= 100 ? `All (${opt})` : opt}
              </option>
            ))}
          </select>
        </label>

        <button className="page-btn" disabled={safePage <= 1} onClick={() => onPageChange(1)} title="First page">
          «
        </button>
        <button className="page-btn" disabled={safePage <= 1} onClick={() => onPageChange(safePage - 1)}>
          Prev
        </button>

        {windowStart > 1 && (
          <>
            <button className="page-btn" onClick={() => onPageChange(1)}>1</button>
            {windowStart > 2 && <span style={{ color: "var(--muted)", padding: "0 4px" }}>…</span>}
          </>
        )}

        {pageNumbers.map((p) => (
          <button
            key={p}
            className={`page-btn ${p === safePage ? "active" : ""}`}
            onClick={() => onPageChange(p)}
          >
            {p}
          </button>
        ))}

        {windowEnd < totalPages && (
          <>
            {windowEnd < totalPages - 1 && <span style={{ color: "var(--muted)", padding: "0 4px" }}>…</span>}
            <button className="page-btn" onClick={() => onPageChange(totalPages)}>{totalPages}</button>
          </>
        )}

        <button className="page-btn" disabled={safePage >= totalPages} onClick={() => onPageChange(safePage + 1)}>
          Next
        </button>
        <button className="page-btn" disabled={safePage >= totalPages} onClick={() => onPageChange(totalPages)} title="Last page">
          »
        </button>
      </div>
    </div>
  );
};
