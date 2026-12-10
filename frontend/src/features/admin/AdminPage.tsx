import { Pagination } from "../../shared/ui/Pagination";
import {
  ArrowUpRight,
  Ban,
  Check,
  Clock,
  Download,
  EyeOff,
  Flag,
  HelpCircle,
  Search,
  Shield,
  Trash2,
  UserRound,
} from "lucide-react";
import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { apiPage, post, put } from "../../shared/api/client";
import { date, money } from "../../shared/lib/format";
import { Avatar } from "../../shared/ui/Avatar";
import { Button } from "../../shared/ui/Button";
import { Empty, ErrorBox, Loading } from "../../shared/ui/Feedback";
import { Modal } from "../../shared/ui/Modal";
import { banDate } from "../account/BanScreen";
import { ProductArt } from "../projects/components/ProductArt";
import { Status } from "../projects/components/Status";
import type { Project } from "../projects/types";

type AdminUser = {
  avatarUrl?: string | null;
  id: string;
  name: string;
  email: string;
  role: string;
  blocked: boolean;
  ban?: import("../account/types").Ban;
  githubLogin?: string;
  createdAt: string;
};

type AdminReport = {
  id: string;
  reporterId: string;
  projectId?: string;
  messageId?: string;
  reason: string;
  status: string;
  resolution?: string;
  createdAt: string;
  reportedMessage?: string;
};

type Support = {
  buyerName?: string;
  id: string;
  buyerId: string;
  subject: string;
  status: string;
  updatedAt: string;
};

type Log = {
  actorName?: string;
  id: number;
  actorId: string;
  action: string;
  target: string;
  reason: string;
  createdAt: string;
};

type AdminData = {
  stats: { pending: number; openReports: number; openSupport: number; users: number; activeOwners: number };
  projects: Project[];
  users: AdminUser[];
  reports: AdminReport[];
  support: Support[];
  logs: Log[];
};

const adminRoleLabels: Record<string, string> = {
  Owner: "Владелец платформы",
  User: "Участник",
  Moderator: "Модератор",
  Admin: "Администратор",
};

const adminLogLabels: Record<string, string> = {
  block: "Аккаунт заблокирован",
  unblock: "Блокировка снята",
  "expire-ban": "Срок блокировки истёк",
  "grant-moderator": "Назначен модератор",
  "revoke-moderator": "Снята роль модератора",
  "grant-admin": "Назначен администратор",
  "revoke-admin": "Снята роль администратора",
  "grant-owner": "Назначен владелец платформы",
  "revoke-owner": "Снята роль владельца",
  "bootstrap-owner": "Назначен первый владелец",
};

export function AdminPage() {
  const { session, version, toast, refresh } = useApp();
  const [data, setData] = useState<AdminData>(),
    [error, setError] = useState(""),
    [tab, setTab] = useState("pending"),
    [search, setSearch] = useState(""),
    [action, setAction] = useState<{
      type: string;
      id: string;
      action: string;
      label: string;
      expectedRole?: string;
      userName?: string;
      userBlocked?: boolean;
    }>(),
    [reason, setReason] = useState(""),
    [banDuration, setBanDuration] = useState("10080"),
    [customBanMinutes, setCustomBanMinutes] = useState("120"),
    [busy, setBusy] = useState(false);
  const [page, setPage] = useState(1);
  const [more, setMore] = useState(false);
  const section = tab === "pending" ? "projects" : tab;
  const load = async (signal?: AbortSignal) => {
    const query = new URLSearchParams({ [section + "-page"]: String(page), [section + "-q"]: search });
    if (tab === "pending") query.set("projects-review", "pending");
    try {
      const result = await apiPage<AdminData>("/admin?" + query, { signal });
      if (signal?.aborted) return;
      setData(result.data);
      setMore(result.headers.get("X-" + section + "-Has-More") === "true");
      setError("");
    } catch (e) { if (!signal?.aborted) setError((e as Error).message); }
  };
  useEffect(() => {
    const controller = new AbortController();
    const timer = setTimeout(() => {
      if (["Owner", "Admin", "Moderator"].includes(session.user?.role || "")) void load(controller.signal);
    }, 200);
    return () => { clearTimeout(timer); controller.abort(); };
  }, [version, session.user?.id, page, tab, search]);
  if (!["Owner", "Admin", "Moderator"].includes(session.user?.role || ""))
    return (
      <div className="container">
        <Empty
          title="Эта часть платформы для команды"
          description="Сервер проверяет права модератора или администратора."
        />
      </div>
    );
  const open = (type: string, id: string, value: string, label: string) => {
    setReason("");
    setBanDuration("10080");
    setCustomBanMinutes("120");
    const targetUser =
      type === "role" || type === "platformRole" || type === "user"
        ? data?.users.find((user) => user.id === id)
        : undefined;
    setAction({
      type,
      id,
      action: value,
      label,
      expectedRole: targetUser?.role,
      userBlocked: targetUser?.blocked,
      userName: targetUser
        ? `${targetUser.name} (${targetUser.email})`
        : undefined,
    });
  };
  const moderate = async (id: string, action: string, reason?: string) => {
    await post("/admin/projects/" + id, {
      action,
      reason,
      expectedUpdatedAt: data?.projects.find((project) => project.id === id)
        ?.updatedAt,
    });
    await load();
    toast("Решение сохранено в журнале");
  };
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!action) return;
    setBusy(true);
    try {
      if (action.type === "project")
        await moderate(action.id, action.action, reason);
      else if (action.type === "user")
        await post("/admin/users/" + action.id, {
          reason,
          blocked: !action.userBlocked,
          expectedBlocked: action.userBlocked,
          durationMinutes:
            action.userBlocked || banDuration === "permanent"
              ? null
              : Number(
                  banDuration === "custom" ? customBanMinutes : banDuration,
                ),
        });
      else if (action.type === "role")
        await put("/admin/users/" + action.id + "/role", {
          role: action.action,
          expectedRole: action.expectedRole,
          reason,
        });
      else if (action.type === "platformRole") {
        await put("/admin/users/" + action.id + "/platform-role", {
          role: action.action,
          expectedRole: action.expectedRole,
          reason,
        });
        if (action.id === session.user?.id) {
          await refresh();
          toast("Ваша роль изменена. Войдите заново.");
          setAction(undefined);
          return;
        }
      } else await post("/admin/reports/" + action.id, { reason });
      await load();
      setAction(undefined);
      toast("Изменения сохранены");
    } catch (e) {
      toast((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  const isOwner = session.user?.role === "Owner";
  const activeOwners =
    data?.stats.activeOwners || 0;
  const lastOwner = (user: AdminUser) =>
    user.role === "Owner" && !user.blocked && activeOwners <= 1;
  return (
    <div className="container admin-page">
      <div className="page-heading">
        <div>
          <span className="section-kicker">
            <Shield size={15} />
            КОМАНДА ANYBYTE
          </span>
          <h1>
            Порядок за кулисами<span className="blue-dot">.</span>
          </h1>
          <p>Прозрачная модерация, безопасное сообщество.</p>
        </div>
        <span className="tag">{adminRoleLabels[session.user?.role || ""]}</span>
      </div>
      {error && <ErrorBox>{error}</ErrorBox>}
      <div className="admin-stats">
        <div>
          <Clock size={20} />
          <strong>
            {data?.stats.pending ?? "—"}
          </strong>
          <span>Ждут проверки</span>
        </div>
        <div>
          <Flag size={20} />
          <strong>
            {data?.stats.openReports ?? "—"}
          </strong>
          <span>Открытых жалоб</span>
        </div>
        <div>
          <HelpCircle size={20} />
          <strong>
            {data?.stats.openSupport ?? "—"}
          </strong>
          <span>Обращений</span>
        </div>
        <div>
          <UserRound size={20} />
          <strong>{data?.stats.users ?? "—"}</strong>
          <span>Пользователей</span>
        </div>
      </div>
      <div className="workspace-tabs admin-tabs">
        {[
          ["pending", "На модерации"],
          ["projects", "Все проекты"],
          ["users", "Пользователи"],
          ["reports", "Жалобы"],
          ["support", "Поддержка"],
          ["logs", "Журнал действий"],
        ].map(([key, label]) => (
          <button
            className={tab === key ? "active" : ""}
            key={key}
            onClick={() => {
              setPage(1);
              setTab(key);
              setSearch("");
            }}
          >
            {label}
          </button>
        ))}
      </div>
      <div className="admin-search">
        <Search size={18} />
        <input
          aria-label="Поиск в панели управления"
          placeholder="Поиск по текущему разделу"
          value={search}
          onChange={(e) => { setPage(1); setSearch(e.target.value); }}
        />
      </div>
      {!data ? (
        <Loading />
      ) : (
        <div className="workspace-panel">
          {["pending", "projects"].includes(tab) ? (
            <>
              {data.projects.length === 0 ? (
                <Empty
                  title="Здесь всё в порядке"
                  description="Нет проектов, подходящих под условия."
                />
              ) : (
                data.projects
                  .map((p) => (
                    <div className="admin-project-row" key={p.id}>
                      <div className="table-cover">
                        <ProductArt kind={p.cover} />
                      </div>
                      <div className="admin-project-info">
                        <Link to={"/projects/" + p.id}>
                          <h3>
                            {p.title}
                            <ArrowUpRight size={14} />
                          </h3>
                        </Link>
                        <p>
                          {p.seller.name} · {money(p.price)} ·{" "}
                          {p.source === "zip"
                            ? "ZIP · ручная проверка"
                            : p.source === "demo"
                              ? "Демо-источник"
                              : "GitHub"}
                        </p>
                        <Status status={p.status} />
                        {p.reviewReason && <small>{p.reviewReason}</small>}
                        {p.source === "zip" && (
                          <a
                            className="text-link"
                            href={"/api/projects/" + p.id + "/archive"}
                          >
                            <Download size={13} />
                            Скачать ZIP для проверки
                          </a>
                        )}
                      </div>
                      <div className="admin-row-actions">
                        {p.review === "pending" && (
                          <>
                            <Button
                              variant="small"
                              onClick={() =>
                                void moderate(p.id, "approve").catch((e) =>
                                  toast(e.message),
                                )
                              }
                            >
                              <Check size={15} />
                              Одобрить
                            </Button>
                            <Button
                              variant="small secondary"
                              onClick={() =>
                                open(
                                  "project",
                                  p.id,
                                  "reject",
                                  "Отклонить «" + p.title + "»",
                                )
                              }
                            >
                              Отклонить
                            </Button>
                          </>
                        )}
                        {p.status === "selling" && (
                          <button
                            className="icon-button"
                            aria-label={"Скрыть " + p.title}
                            onClick={() =>
                              open(
                                "project",
                                p.id,
                                "hide",
                                "Скрыть «" + p.title + "»",
                              )
                            }
                          >
                            <EyeOff size={17} />
                          </button>
                        )}
                        {["Owner", "Admin"].includes(
                          session.user?.role || "",
                        ) && (
                          <button
                            className="icon-button danger"
                            aria-label={"Удалить " + p.title}
                            onClick={() =>
                              open(
                                "project",
                                p.id,
                                "delete",
                                "Удалить «" + p.title + "»",
                              )
                            }
                          >
                            <Trash2 size={17} />
                          </button>
                        )}
                      </div>
                    </div>
                  ))
              )}
            </>
          ) : tab === "users" ? (
            <div className="admin-users">
              {data.users
                .map((u) => (
                  <div key={u.id}>
                    <Avatar name={u.name} src={u.avatarUrl} />
                    <div>
                      <strong>{u.name}</strong>
                      <small>{u.email}</small>
                    </div>
                    <span className="tag">
                      {adminRoleLabels[u.role] || u.role}
                    </span>
                    <span className={u.blocked ? "danger" : "muted"}>
                      {u.blocked ? "Заблокирован" : "Активен"}
                      {u.blocked && (
                        <>
                          <small>
                            {u.ban?.until
                              ? `До ${banDate(u.ban.until)}`
                              : "Бессрочно"}
                          </small>
                          <small className="ban-reason">{u.ban?.reason}</small>
                        </>
                      )}
                    </span>
                    {(isOwner ||
                      (session.user?.role === "Admin" &&
                        !["Owner", "Admin"].includes(u.role))) && (
                      <div className="admin-user-actions">
                        {isOwner ? (
                          <Button
                            variant="small secondary"
                            disabled={
                              busy ||
                              lastOwner(u) ||
                              (u.blocked && u.role === "User")
                            }
                            title={
                              lastOwner(u)
                                ? "Сначала назначьте другого владельца"
                                : u.blocked && u.role === "User"
                                  ? "Сначала разблокируйте пользователя"
                                  : undefined
                            }
                            onClick={() =>
                              open(
                                "platformRole",
                                u.id,
                                u.blocked || ["Owner", "Admin"].includes(u.role)
                                  ? "User"
                                  : "Admin",
                                "Изменить роль пользователя",
                              )
                            }
                          >
                            <Shield size={14} />
                            Изменить роль
                          </Button>
                        ) : (
                          <Button
                            variant="small secondary"
                            disabled={
                              busy || (u.blocked && u.role !== "Moderator")
                            }
                            title={
                              u.blocked && u.role !== "Moderator"
                                ? "Сначала разблокируйте пользователя"
                                : undefined
                            }
                            onClick={() =>
                              open(
                                "role",
                                u.id,
                                u.role === "Moderator" ? "User" : "Moderator",
                                u.role === "Moderator"
                                  ? "Снять роль модератора"
                                  : "Назначить модератором",
                              )
                            }
                          >
                            <Shield size={14} />
                            {u.role === "Moderator"
                              ? "Снять роль модератора"
                              : "Назначить модератором"}
                          </Button>
                        )}
                        {u.id !== session.user?.id && (
                          <Button
                            variant="small secondary"
                            disabled={busy || lastOwner(u)}
                            title={
                              lastOwner(u)
                                ? "Нельзя заблокировать последнего владельца"
                                : undefined
                            }
                            onClick={() =>
                              open(
                                "user",
                                u.id,
                                "block",
                                u.blocked
                                  ? "Разблокировать пользователя"
                                  : "Заблокировать пользователя",
                              )
                            }
                          >
                            <Ban size={14} />
                            {u.blocked ? "Разблокировать" : "Заблокировать"}
                          </Button>
                        )}
                        {lastOwner(u) && (
                          <small>Последний активный владелец</small>
                        )}
                      </div>
                    )}
                  </div>
                ))}
            </div>
          ) : tab === "reports" ? (
            <>
              {data.reports.length ? (
                data.reports
                  .map((r) => (
                    <div className="report-admin-card" key={r.id}>
                      <div>
                        <span className="tag">
                          {r.status === "open" ? "Открыта" : "Рассмотрена"}
                        </span>
                        <small>{date(r.createdAt)}</small>
                      </div>
                      <h3>{r.reason}</h3>
                      {r.projectId && (
                        <Link
                          className="text-link"
                          to={"/projects/" + r.projectId}
                        >
                          Открыть объявление <ArrowUpRight size={14} />
                        </Link>
                      )}
                      {r.reportedMessage && (
                        <>
                          <small>Сообщение, на которое пожаловались</small>
                          <blockquote>{r.reportedMessage}</blockquote>
                          <p className="hint">
                            Доступ к остальной личной переписке не
                            предоставляется.
                          </p>
                        </>
                      )}
                      {r.resolution ? (
                        <p>Решение: {r.resolution}</p>
                      ) : (
                        <Button
                          variant="small secondary"
                          onClick={() =>
                            open(
                              "report",
                              r.id,
                              "resolve",
                              "Рассмотреть жалобу",
                            )
                          }
                        >
                          Добавить решение
                        </Button>
                      )}
                    </div>
                  ))
              ) : (
                <Empty title="Жалоб пока нет" />
              )}
            </>
          ) : tab === "support" ? (
            <>
              {data.support.length ? (
                data.support
                  .map((c) => (
                    <div className="support-row" key={c.id}>
                      <span className="support-icon">
                        <HelpCircle size={23} />
                      </span>
                      <div>
                        <h3>{c.subject}</h3>
                        <p>
                          {c.buyerName} ·{" "}
                          {date(c.updatedAt)} ·{" "}
                          {c.status === "closed" ? "Закрыто" : "Открыто"}
                        </p>
                      </div>
                      <Link
                        className="button small secondary"
                        to={"/messages/" + c.id}
                      >
                        Открыть <ArrowUpRight size={14} />
                      </Link>
                      {c.status === "open" && (
                        <button
                          className="text-button"
                          onClick={async () => {
                            try {
                              await post("/admin/support/" + c.id + "/close");
                              await load();
                              toast("Обращение закрыто");
                            } catch (e) {
                              toast((e as Error).message);
                            }
                          }}
                        >
                          Закрыть
                        </button>
                      )}
                    </div>
                  ))
              ) : (
                <Empty title="Нет обращений в поддержку" />
              )}
            </>
          ) : (
            <>
              {data.logs.length ? (
                <div className="admin-log-list">
                  {data.logs
                    .map((l) => (
                      <div key={l.id}>
                        <Shield size={16} />
                        <div>
                          <strong>
                            {adminLogLabels[l.action] || l.action}
                          </strong>
                          <span>{l.reason || "Без комментария"}</span>
                          <code>{l.target}</code>
                        </div>
                        <small>
                          {l.actorName}
                          <br />
                          {date(l.createdAt)}
                        </small>
                      </div>
                    ))}
                </div>
              ) : (
                <Empty
                  title="Журнал пока пуст"
                  description="Решения модераторов и администраторов сохраняются здесь."
                />
              )}
            </>
          )}
        </div>
      )}
      {data && <Pagination page={page} more={more} onChange={setPage} />}
      {action && (
        <Modal
          title={action.label}
          onClose={() => {
            if (!busy) setAction(undefined);
          }}
        >
          <form className="form-stack" onSubmit={submit}>
            {action.type === "user" && (
              <>
                <p>
                  Пользователь: <strong>{action.userName}</strong>.{" "}
                  {action.userBlocked
                    ? "Решение сохранится в журнале."
                    : "Причина будет видна пользователю после входа."}
                </p>
                {!action.userBlocked && (
                  <>
                    <label>
                      Срок блокировки
                      <select
                        value={banDuration}
                        disabled={busy}
                        onChange={(e) => setBanDuration(e.target.value)}
                      >
                        <option value="60">1 час</option>
                        <option value="1440">1 день</option>
                        <option value="10080">7 дней</option>
                        <option value="43200">30 дней</option>
                        <option value="custom">Другой срок</option>
                        <option value="permanent">Бессрочно</option>
                      </select>
                    </label>
                    {banDuration === "custom" && (
                      <label>
                        Срок в минутах (от 1 минуты до 365 дней)
                        <input
                          type="number"
                          required
                          min={1}
                          max={525600}
                          step={1}
                          value={customBanMinutes}
                          disabled={busy}
                          onChange={(e) => setCustomBanMinutes(e.target.value)}
                        />
                      </label>
                    )}
                    <p className="muted">
                      {banDuration === "permanent"
                        ? "Блокировка действует до ручного снятия."
                        : "Срок отсчитывается сервером после сохранения. Доступ восстановится автоматически."}
                    </p>
                  </>
                )}
              </>
            )}
            {(action.type === "role" || action.type === "platformRole") && (
              <div className="notice">
                <p>
                  Пользователь: <strong>{action.userName}</strong>. Новая роль:{" "}
                  <strong>{adminRoleLabels[action.action]}</strong>.
                  {action.action === "Moderator" &&
                    " Будет доступна модерация объявлений, жалоб и обращений в поддержку."}{" "}
                  {action.action === "Admin" &&
                    " Будет доступно управление модераторами, блокировками пользователей и удалением объявлений. "}
                  {action.action === "Owner" &&
                    " Владелец получает управление администраторами и другими владельцами платформы. "}
                  Изменение и причина сохранятся в журнале. Пользователю
                  потребуется повторный вход.
                </p>
              </div>
            )}
            {action.type === "platformRole" && (
              <label>
                Новая роль
                <select
                  value={action.action}
                  onChange={(e) =>
                    setAction((current) =>
                      current
                        ? { ...current, action: e.target.value }
                        : current,
                    )
                  }
                  disabled={busy}
                >
                  {Object.entries(adminRoleLabels)
                    .filter(
                      ([role]) =>
                        role !== action.expectedRole &&
                        (!action.userBlocked || role === "User"),
                    )
                    .map(([role, label]) => (
                      <option key={role} value={role}>
                        {label}
                      </option>
                    ))}
                </select>
              </label>
            )}
            {action.action === "delete" && (
              <div className="notice">
                Объявление будет удалено из каталога, исходный ZIP удалится с
                сервера. Диалоги и журнал действий сохранятся.
              </div>
            )}
            <label>
              {action.type === "role" || action.type === "platformRole"
                ? "Причина изменения роли"
                : "Причина или решение"}
              <textarea
                required
                minLength={3}
                maxLength={2000}
                rows={4}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                placeholder="Объясните решение пользователю"
              />
            </label>
            <Button type="submit" disabled={busy}>
              {busy ? "Сохраняем…" : "Сохранить решение"}
            </Button>
          </form>
        </Modal>
      )}
    </div>
  );
}
