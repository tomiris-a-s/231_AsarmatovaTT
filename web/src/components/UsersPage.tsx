// Конвертер пакетов задач. Задание 3.
// Страница администратора: регистрация пользователей и права на конвертацию.

import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../api/client';
import type { Format, Right, Role, User } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { useToasts } from './Toasts';
import { Busy, Confirm, Spinner, formatDate } from './common';

const ANY = '*';

export function UsersPage({ formats }: { formats: Format[] }) {
  const { user: current } = useAuth();
  const toasts = useToasts();
  const [users, setUsers] = useState<User[]>([]);
  const [loading, setLoading] = useState(true);
  const [pending, setPending] = useState<{ user: User; action: 'delete' | Role } | null>(null);

  const readable = formats.filter((f) => f.canRead).map((f) => f.format);
  const writable = formats.filter((f) => f.canWrite).map((f) => f.format);

  const load = useCallback(async () => {
    try {
      setUsers(await api.users());
    } catch (e) {
      toasts.error(e instanceof Error ? e.message : 'Не удалось получить список пользователей');
    } finally {
      setLoading(false);
    }
  }, [toasts]);

  useEffect(() => {
    void load();
    // список загружается один раз при открытии вкладки
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  async function run(action: () => Promise<unknown>, done: string) {
    try {
      await action();
      await load();
      toasts.ok(done);
    } catch (e) {
      toasts.error(e instanceof Error ? e.message : 'Действие не выполнено');
    }
  }

  function confirmed() {
    if (!pending) return;
    const { user, action } = pending;
    setPending(null);

    if (action === 'delete') {
      void run(() => api.deleteUser(user.userName), `Пользователь ${user.userName} удалён`);
    } else {
      void run(() => api.setRole(user.userName, action), `Роль ${user.userName} изменена`);
    }
  }

  if (loading) return <Spinner text="Загрузка пользователей…" />;

  return (
    <div className="page">
      <CreateUserForm
        readable={readable}
        writable={writable}
        onCreate={(name, password, role, rights) =>
          run(
            () => api.createUser(name, password, role, rights),
            `Пользователь ${name} зарегистрирован`,
          )
        }
      />

      <section className="card">
        <h2>Пользователи — {users.length}</h2>

        <div className="users">
          {users.map((user) => (
            <UserCard
              key={user.userName}
              user={user}
              isSelf={user.userName === current?.userName}
              readable={readable}
              writable={writable}
              onSetRights={(rights) =>
                run(() => api.setRights(user.userName, rights), `Права ${user.userName} сохранены`)
              }
              onAskRole={(role) => setPending({ user, action: role })}
              onAskDelete={() => setPending({ user, action: 'delete' })}
            />
          ))}
        </div>
      </section>

      {pending && (
        <Confirm
          title={pending.action === 'delete' ? 'Удалить пользователя?' : 'Сменить роль?'}
          text={
            pending.action === 'delete'
              ? `Учётная запись ${pending.user.userName} будет удалена без возможности вернуть. ` +
                'Загруженные им пакеты останутся на диске.'
              : pending.action === 'Admin'
                ? `${pending.user.userName} станет администратором: сможет выдавать права, ` +
                  'заводить пользователей и ставить модули.'
                : `${pending.user.userName} станет обычным пользователем и потеряет ` +
                  'доступ к управлению. Текущий сеанс будет закрыт.'
          }
          confirmLabel={pending.action === 'delete' ? 'Удалить' : 'Сменить роль'}
          onConfirm={confirmed}
          onCancel={() => setPending(null)}
        />
      )}
    </div>
  );
}

function CreateUserForm({
  readable,
  writable,
  onCreate,
}: {
  readable: string[];
  writable: string[];
  onCreate: (name: string, password: string, role: Role, rights: Right[]) => Promise<void>;
}) {
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<Role>('User');
  const [rights, setRights] = useState<Right[]>([]);
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);

    try {
      await onCreate(userName.trim(), password, role, rights);
      setUserName('');
      setPassword('');
      setRights([]);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card">
      <h2>Регистрация пользователя</h2>

      <form onSubmit={submit}>
        <div className="row">
          <div className="input-group">
            <label htmlFor="new-name">Имя</label>
            <input
              id="new-name"
              value={userName}
              onChange={(e) => setUserName(e.target.value)}
              placeholder="например, ivanov"
              required
            />
          </div>

          <div className="input-group">
            <label htmlFor="new-password">Пароль</label>
            <input
              id="new-password"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
            />
          </div>

          <div className="input-group">
            <label htmlFor="new-role">Роль</label>
            <select id="new-role" value={role} onChange={(e) => setRole(e.target.value as Role)}>
              <option value="User">Пользователь</option>
              <option value="Admin">Администратор</option>
            </select>
          </div>
        </div>

        {role === 'User' ? (
          <RightsEditor
            rights={rights}
            readable={readable}
            writable={writable}
            onChange={setRights}
          />
        ) : (
          <p className="muted">Администратору доступны все направления преобразования.</p>
        )}

        <button type="submit" disabled={busy || userName.trim() === '' || password === ''}>
          <Busy busy={busy}>Зарегистрировать</Busy>
        </button>
      </form>
    </section>
  );
}

function UserCard({
  user,
  isSelf,
  readable,
  writable,
  onSetRights,
  onAskRole,
  onAskDelete,
}: {
  user: User;
  isSelf: boolean;
  readable: string[];
  writable: string[];
  onSetRights: (rights: Right[]) => Promise<void>;
  onAskRole: (role: Role) => void;
  onAskDelete: () => void;
}) {
  const [rights, setRights] = useState<Right[]>(user.rights);
  const changed = JSON.stringify(rights) !== JSON.stringify(user.rights);

  return (
    <article className="user-card">
      <header className="card-head">
        <div className="row tight">
          <span className="avatar" aria-hidden="true">
            {user.userName.slice(0, 1).toUpperCase()}
          </span>
          <div>
            <div className="user-title">
              {user.userName}
              {isSelf && <span className="badge">это вы</span>}
            </div>
            <div className="muted small">заведён {formatDate(user.createdAt)}</div>
          </div>
        </div>

        <div className="row tight">
          <select
            value={user.role}
            onChange={(e) => onAskRole(e.target.value as Role)}
            aria-label={`Роль пользователя ${user.userName}`}
          >
            <option value="User">Пользователь</option>
            <option value="Admin">Администратор</option>
          </select>

          <button className="danger ghost" onClick={onAskDelete} disabled={isSelf}>
            Удалить
          </button>
        </div>
      </header>

      {user.role === 'Admin' ? (
        <p className="muted">Администратору доступны все направления преобразования.</p>
      ) : (
        <>
          <RightsEditor
            rights={rights}
            readable={readable}
            writable={writable}
            onChange={setRights}
          />

          {changed && (
            <div className="row tight">
              <button onClick={() => onSetRights(rights)}>Сохранить права</button>
              <button className="ghost" onClick={() => setRights(user.rights)}>
                Отменить
              </button>
              <span className="muted small">есть несохранённые изменения</span>
            </div>
          )}
        </>
      )}
    </article>
  );
}

function RightsEditor({
  rights,
  readable,
  writable,
  onChange,
}: {
  rights: Right[];
  readable: string[];
  writable: string[];
  onChange: (rights: Right[]) => void;
}) {
  const [from, setFrom] = useState(ANY);
  const [to, setTo] = useState(ANY);

  function add() {
    if (rights.some((r) => r.from === from && r.to === to)) return;
    onChange([...rights, { from, to }]);
  }

  return (
    <div className="rights">
      <div className="rights-list">
        {rights.length === 0 && (
          <span className="muted small">Прав нет — конвертировать нельзя</span>
        )}

        {rights.map((right, index) => (
          <span className="chip" key={`${right.from}>${right.to}`}>
            {label(right.from)} <span aria-hidden="true">→</span> {label(right.to)}
            <button
              className="chip-remove"
              onClick={() => onChange(rights.filter((_, i) => i !== index))}
              aria-label={`Убрать право ${label(right.from)} в ${label(right.to)}`}
              type="button"
            >
              ×
            </button>
          </span>
        ))}
      </div>

      <div className="row tight">
        <select value={from} onChange={(e) => setFrom(e.target.value)} aria-label="Из формата">
          <option value={ANY}>любой формат</option>
          {readable.map((f) => (
            <option key={f} value={f}>
              {f}
            </option>
          ))}
        </select>

        <span aria-hidden="true">→</span>

        <select value={to} onChange={(e) => setTo(e.target.value)} aria-label="В формат">
          <option value={ANY}>любой формат</option>
          {writable.map((f) => (
            <option key={f} value={f}>
              {f}
            </option>
          ))}
        </select>

        <button type="button" className="ghost" onClick={add}>
          Добавить право
        </button>
      </div>
    </div>
  );
}

function label(format: string): string {
  return format === ANY ? 'любой' : format;
}
