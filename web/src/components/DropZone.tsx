// Конвертер пакетов задач. Задание 3.
// Загрузка пакета: архив можно перетащить мышью или выбрать обычным окном.

import { useRef, useState } from 'react';
import type { DragEvent } from 'react';

export function DropZone({
  busy,
  disabled,
  onFile,
}: {
  busy: boolean;
  disabled: boolean;
  onFile: (file: File) => void;
}) {
  const [over, setOver] = useState(false);
  const [rejected, setRejected] = useState<string | null>(null);
  const input = useRef<HTMLInputElement>(null);

  function take(file: File | undefined) {
    if (!file) return;

    if (!file.name.toLowerCase().endsWith('.zip')) {
      setRejected(`${file.name} — это не ZIP-архив`);
      return;
    }

    setRejected(null);
    onFile(file);
  }

  function onDrop(event: DragEvent) {
    event.preventDefault();
    setOver(false);
    if (disabled || busy) return;
    take(event.dataTransfer.files?.[0]);
  }

  function onDragOver(event: DragEvent) {
    event.preventDefault();
    if (!disabled && !busy) setOver(true);
  }

  const state = disabled ? 'disabled' : busy ? 'busy' : over ? 'over' : 'idle';

  return (
    <>
      <div
        className={`dropzone dropzone-${state}`}
        onDrop={onDrop}
        onDragOver={onDragOver}
        onDragLeave={() => setOver(false)}
        onClick={() => !disabled && !busy && input.current?.click()}
        onKeyDown={(e) => {
          if ((e.key === 'Enter' || e.key === ' ') && !disabled && !busy) input.current?.click();
        }}
        role="button"
        tabIndex={disabled ? -1 : 0}
        aria-label="Выбрать ZIP-архив пакета"
        aria-disabled={disabled}
      >
        <div className="dropzone-icon" aria-hidden="true">
          {busy ? <span className="spinner-dot spinner-big" /> : '↑'}
        </div>

        <div className="dropzone-title">
          {busy
            ? 'Проверяем пакет…'
            : over
              ? 'Отпустите файл'
              : 'Перетащите ZIP-архив пакета сюда'}
        </div>

        {!busy && <div className="muted">или нажмите, чтобы выбрать файл</div>}

        <input
          ref={input}
          type="file"
          accept=".zip,application/zip"
          hidden
          onChange={(e) => {
            const file = e.target.files?.[0];
            e.target.value = '';
            take(file);
          }}
        />
      </div>

      {rejected && <div className="dropzone-rejected">{rejected}</div>}
    </>
  );
}
