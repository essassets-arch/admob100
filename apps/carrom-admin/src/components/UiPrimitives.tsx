import React, { useEffect } from "react";
import { IconChevronLeft, IconChevronRight, IconClose, IconRefresh } from "./Icons";
import { formatNum } from "../api";

export interface ToastItem {
  id: string;
  kind: "success" | "error" | "info";
  message: string;
}

export const ToastStack: React.FC<{ toasts: ToastItem[]; onDismiss: (id: string) => void }> = ({
  toasts,
  onDismiss,
}) => (
  <div className="cc-toast-stack" role="status" aria-live="polite">
    {toasts.map((t) => (
      <div key={t.id} className={`cc-toast ${t.kind}`}>
        <span>{t.message}</span>
        <button
          type="button"
          className="cc-icon-btn"
          style={{ color: "#d6cab9", width: 24, height: 24 }}
          onClick={() => onDismiss(t.id)}
          aria-label="Dismiss notification"
        >
          <IconClose size={14} />
        </button>
      </div>
    ))}
  </div>
);

export const StatusBadge: React.FC<{
  tone: "success" | "warning" | "danger" | "info" | "neutral";
  label: string;
}> = ({ tone, label }) => (
  <span className={`cc-badge cc-badge-${tone}`}>
    <span className="cc-badge-dot" />
    {label}
  </span>
);

export const SkeletonRows: React.FC<{ rows?: number; cols?: number }> = ({ rows = 6, cols = 5 }) => (
  <div className="cc-table-wrap">
    <table className="cc-table">
      <tbody>
        {Array.from({ length: rows }).map((_, r) => (
          <tr key={r}>
            {Array.from({ length: cols }).map((__, c) => (
              <td key={c}>
                <div className="cc-skeleton" style={{ width: c === 0 ? "70%" : "55%" }} />
              </td>
            ))}
          </tr>
        ))}
      </tbody>
    </table>
  </div>
);

export const EmptyState: React.FC<{
  title: string;
  description: string;
  actionLabel?: string;
  onAction?: () => void;
}> = ({ title, description, actionLabel, onAction }) => (
  <div className="cc-empty">
    <h4>{title}</h4>
    <p style={{ margin: 0, maxWidth: 420, fontSize: 13 }}>{description}</p>
    {actionLabel && onAction ? (
      <button type="button" className="cc-btn cc-btn-primary" style={{ marginTop: 8 }} onClick={onAction}>
        {actionLabel}
      </button>
    ) : null}
  </div>
);

export const ErrorCard: React.FC<{ message: string; onRetry: () => void }> = ({ message, onRetry }) => (
  <div className="cc-card">
    <div className="cc-error-box" role="alert">
      <h4>Could not load this view</h4>
      <p style={{ margin: 0, maxWidth: 420, fontSize: 13 }}>{message}</p>
      <button type="button" className="cc-btn" style={{ marginTop: 8 }} onClick={onRetry}>
        <IconRefresh size={14} /> Retry
      </button>
    </div>
  </div>
);

export const PaginationBar: React.FC<{
  page: number;
  limit: number;
  total: number;
  totalPages: number;
  onPageChange: (page: number) => void;
}> = ({ page, limit, total, totalPages, onPageChange }) => {
  const from = total === 0 ? 0 : (page - 1) * limit + 1;
  const to = Math.min(total, page * limit);
  return (
    <div className="cc-pagination">
      <span className="num">
        Showing {formatNum(from)}–{formatNum(to)} of {formatNum(total)}
      </span>
      <div className="cc-actions-row">
        <button
          type="button"
          className="cc-btn cc-btn-sm"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          <IconChevronLeft size={14} /> Prev
        </button>
        <span className="mono" style={{ fontSize: 12, padding: "0 4px" }}>
          {page} / {Math.max(1, totalPages)}
        </span>
        <button
          type="button"
          className="cc-btn cc-btn-sm"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          Next <IconChevronRight size={14} />
        </button>
      </div>
    </div>
  );
};

export const Modal: React.FC<{
  title: string;
  subtitle?: string;
  onClose: () => void;
  footer?: React.ReactNode;
  children: React.ReactNode;
}> = ({ title, subtitle, onClose, footer, children }) => {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  return (
    <div className="cc-backdrop" onClick={(e) => e.target === e.currentTarget && onClose()}>
      <div className="cc-modal" role="dialog" aria-modal="true" aria-label={title}>
        <div className="cc-modal-head">
          <div>
            <h3 className="cc-card-title">{title}</h3>
            {subtitle ? <p className="cc-card-sub">{subtitle}</p> : null}
          </div>
          <button type="button" className="cc-icon-btn" onClick={onClose} aria-label="Close dialog">
            <IconClose size={17} />
          </button>
        </div>
        <div className="cc-modal-body">{children}</div>
        {footer ? <div className="cc-modal-foot">{footer}</div> : null}
      </div>
    </div>
  );
};

export const SlideDrawer: React.FC<{
  title: string;
  subtitle?: string;
  onClose: () => void;
  footer?: React.ReactNode;
  children: React.ReactNode;
}> = ({ title, subtitle, onClose, footer, children }) => {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  return (
    <div className="cc-drawer-backdrop" onClick={(e) => e.target === e.currentTarget && onClose()}>
      <div className="cc-drawer" role="dialog" aria-modal="true" aria-label={title}>
        <div className="cc-drawer-head">
          <div>
            <h3 className="cc-card-title">{title}</h3>
            {subtitle ? <p className="cc-card-sub">{subtitle}</p> : null}
          </div>
          <button type="button" className="cc-icon-btn" onClick={onClose} aria-label="Close drawer">
            <IconClose size={18} />
          </button>
        </div>
        <div className="cc-drawer-body">{children}</div>
        {footer ? <div className="cc-drawer-foot">{footer}</div> : null}
      </div>
    </div>
  );
};

export const MiniAreaChart: React.FC<{
  data: Array<{ label: string; value: number; secondary?: number }>;
  color?: string;
  secondaryColor?: string;
  height?: number;
}> = ({ data, color = "#0F6E4A", secondaryColor = "#B07419", height = 165 }) => {
  const width = 560;
  const padX = 10;
  const padY = 14;
  const vals = data.flatMap((d) => (d.secondary !== undefined ? [d.value, d.secondary] : [d.value]));
  const maxVal = Math.max(1, ...vals);
  const stepX = data.length > 1 ? (width - padX * 2) / (data.length - 1) : 0;

  const toPoints = (arr: number[]) =>
    arr.map((v, i) => ({
      x: padX + i * stepX,
      y: height - padY - (v / maxVal) * (height - padY * 2),
    }));

  const primaryPts = toPoints(data.map((d) => d.value));
  const linePath = primaryPts.map((p, i) => `${i === 0 ? "M" : "L"}${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ");
  const areaPath =
    primaryPts.length > 0
      ? `${linePath} L${primaryPts[primaryPts.length - 1].x.toFixed(1)},${(height - padY).toFixed(1)} L${primaryPts[0].x.toFixed(1)},${(height - padY).toFixed(1)} Z`
      : "";

  const hasSecondary = data.some((d) => d.secondary !== undefined);
  const secPts = hasSecondary ? toPoints(data.map((d) => d.secondary ?? 0)) : [];
  const secPath = secPts.map((p, i) => `${i === 0 ? "M" : "L"}${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ");

  return (
    <div style={{ width: "100%" }}>
      <svg viewBox={`0 0 ${width} ${height}`} style={{ width: "100%", height, display: "block" }}>
        {[0.25, 0.5, 0.75, 1].map((r) => {
          const y = height - padY - r * (height - padY * 2);
          return <line key={r} x1={padX} x2={width - padX} y1={y} y2={y} stroke="#ECE6DA" strokeWidth="1" />;
        })}
        {areaPath ? <path d={areaPath} fill={color} fillOpacity="0.12" /> : null}
        {linePath ? <path d={linePath} fill="none" stroke={color} strokeWidth="2.3" strokeLinejoin="round" /> : null}
        {secPath ? (
          <path d={secPath} fill="none" stroke={secondaryColor} strokeWidth="2" strokeDasharray="4 3" />
        ) : null}
        {primaryPts.map((p, i) => (
          <circle key={i} cx={p.x} cy={p.y} r="3" fill={color}>
            <title>{`${data[i].label}: ${formatNum(data[i].value)}${
              data[i].secondary !== undefined ? ` / ${formatNum(data[i].secondary)}` : ""
            }`}</title>
          </circle>
        ))}
      </svg>
      <div
        className="mono"
        style={{
          display: "flex",
          justifyContent: "space-between",
          fontSize: 11,
          color: "var(--text-muted)",
          marginTop: 4,
        }}
      >
        <span>{data[0]?.label ?? ""}</span>
        <span>Peak: {formatNum(maxVal)}</span>
        <span>{data[data.length - 1]?.label ?? ""}</span>
      </div>
    </div>
  );
};
