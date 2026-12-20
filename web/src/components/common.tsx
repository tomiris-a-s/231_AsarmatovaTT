// Конвертер пакетов задач. Задание 3.
// Мелкие части интерфейса, которые нужны на нескольких страницах.

import { useEffect, useRef } from 'react';
import type { ReactNode } from 'react';

export function Notice({
  kind,
  children,
  onClose,
}: {
  kind: 'error' | 'warn' | 'ok' | 'info';
  children: ReactNode;
  onClose?: () => void;
}) {
  return (
    <div className={`notice notice-${kind}`} role={kind === 'error' ? 'alert' : 'status'}>
      <span className="notice-icon" aria-hidden="true">
        {kind === 'error' ? '!' : kind === 'warn' ? '!' : kind === 'ok' ? '✓' : 'i'}
      </span>
      <div className="notice-body">{children}</div>
      {onClose && (
        <button className="icon-button" onClick={onClose} aria-label="Закрыть сообщение">
          ×
        </button>
      )}
    </div>
  );
}

/// Список замечаний, который по умолчанию свёрнут: их бывает много,
/// и они не должны заслонять главное.
export function NoticeList({
  kind,
  title,
  items,
  open,
}: {
  kind: 'error' | 'warn';
  title: string;
  items: string[];
  open?: boolean;
}) {
  if (items.length === 0) return null;

  return (
    <details className={`notice notice-${kind} notice-details`} open={open ?? items.length <= 3}>
      <summary>
        <span className="notice-icon" aria-hidden="true">
          !
        </span>
        {title} — {items.length}
      </summary>
      <ul>
        {items.map((item, index) => (
          <li key={index}>{item}</li>
        ))}
      </ul>
    </details>
  );
}

export function Field({ label, value }: { label: string; value: ReactNode }) {
  if (value === null || value === undefined || value === '') return null;

  return (
    <div className="field">
      <span className="field-label">{label}</span>
      <span className="field-value">{value}</span>
    </div>
  );
}

/// Крупная плитка с числом: главное о пакете видно сразу.
export function Stat({
  value,
  label,
  hint,
  tone,
}: {
  value: ReactNode;
  label: string;
  hint?: string;
  tone?: 'ok' | 'warn';
}) {
  return (
    <div className={`stat${tone ? ` stat-${tone}` : ''}`} title={hint}>
      <div className="stat-value">{value}</div>
      <div className="stat-label">{label}</div>
    </div>
  );
}

export function Spinner({ text }: { text: string }) {
  return (
    <div className="spinner" role="status">
      <span className="spinner-dot" aria-hidden="true" />
      {text}
    </div>
  );
}

/// Кнопка, которая на время работы показывает, что занята.
export function Busy({ busy, children }: { busy: boolean; children: ReactNode }) {
  return (
    <>
      {busy && <span className="spinner-dot" aria-hidden="true" />}
      {children}
    </>
  );
}

/// Таблица на узком экране прокручивается, а не ломает вёрстку.
export function TableWrap({ children }: { children: ReactNode }) {
  return <div className="table-wrap">{children}</div>;
}

export function Empty({ title, hint }: { title: string; hint?: string }) {
  return (
    <div className="empty">
      <div className="empty-title">{title}</div>
      {hint && <div className="muted">{hint}</div>}
    </div>
  );
}

/// Подтверждение перед действием, которое нельзя отменить.
export function Confirm({
  title,
  text,
  confirmLabel,
  onConfirm,
  onCancel,
}: {
  title: string;
  text: string;
  confirmLabel: string;
  onConfirm: () => void;
  onCancel: () => void;
}) {
  const confirmRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    confirmRef.current?.focus();

    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') onCancel();
    }

    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [onCancel]);

  return (
    <div className="overlay" onClick={onCancel}>
      <div
        className="dialog"
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onClick={(e) => e.stopPropagation()}
      >
        <h3>{title}</h3>
        <p>{text}</p>
        <div className="dialog-actions">
          <button className="ghost" onClick={onCancel}>
            Отмена
          </button>
          <button ref={confirmRef} className="danger" onClick={onConfirm}>
            {confirmLabel}
          </button>
        </div>
      </div>
    </div>
  );
}

/// Размер файла в понятных единицах.
export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} Б`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} КБ`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} МБ`;
}

export function formatTime(ms?: number): string | undefined {
  if (ms === undefined || ms === null) return undefined;
  return ms % 1000 === 0 ? `${ms / 1000} с` : `${ms} мс`;
}

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleString('ru-RU', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}
