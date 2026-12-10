import { Pagination } from "../../shared/ui/Pagination";
import {
  ArrowRight,
  ArrowUpRight,
  Ban,
  Check,
  CheckCircle2,
  Flag,
  HelpCircle,
  Lock,
  MessageSquare,
  Package,
  Search,
  Send,
  X,
} from "lucide-react";
import { useEffect, useRef, useState } from "react";
import {
  Link,
  useNavigate,
  useParams,
  useSearchParams,
} from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { api, apiPage, post } from "../../shared/api/client";
import { date, money } from "../../shared/lib/format";
import { Avatar } from "../../shared/ui/Avatar";
import { Button } from "../../shared/ui/Button";
import { Empty, ErrorBox, Loading } from "../../shared/ui/Feedback";
import { Modal } from "../../shared/ui/Modal";
import { ProductArt } from "../projects/components/ProductArt";
import type { Chat, Message } from "./types";

export function Messages() {
  const { id } = useParams();
  const nav = useNavigate();
  const { session, version, toast } = useApp();
  const [params] = useSearchParams();
  const [chats, setChats] = useState<Chat[]>([]),
    [selected, setSelected] = useState<Chat>(),
    [messages, setMessages] = useState<Message[]>([]),
    [text, setText] = useState(""),
    [offerOpen, setOfferOpen] = useState(params.get("offer") === "true"),
    [offer, setOffer] = useState(""),
    [search, setSearch] = useState(""),
    [error, setError] = useState(""),
    [loading, setLoading] = useState(true),
    [busy, setBusy] = useState(false),
    [reported, setReported] = useState<Message>(),
    [reason, setReason] = useState("");
  const bottom = useRef<HTMLDivElement>(null);
  const activeId = useRef(id);
  activeId.current = id;
  const requestNumber = useRef(0);
  const historyInitialized = useRef<string | undefined>(undefined);
  const olderLoading = useRef(false);
  const [page, setPage] = useState(1), [moreChats, setMoreChats] = useState(false);
  const [before, setBefore] = useState<string>(), [moreMessages, setMoreMessages] = useState(false);
  const [olderBusy, setOlderBusy] = useState(false);
  const merge = (old: Message[], fresh: Message[]) => {
    const byId = new Map(old.map(m => [m.id, m]));
    fresh.forEach(m => byId.set(m.id, m));
    return [...byId.values()].sort((a,b) => a.createdAt.localeCompare(b.createdAt) || a.id.localeCompare(b.id));
  };
  const load = async () => {
    const request = ++requestNumber.current;
    const current = id;
    try {
      const [result, history] = await Promise.all([
        apiPage<Chat[]>("/conversations?" + new URLSearchParams({ page: String(page), q: search })),
        current ? apiPage<Message[]>("/conversations/" + current + "/messages") : Promise.resolve(undefined),
      ]);
      let chat = result.data.find(c => c.id === current);
      if (current && !chat) chat = await api<Chat>("/conversations/" + current);
      if (request !== requestNumber.current || current !== activeId.current) return;
      setChats(result.data); setMoreChats(result.headers.get("X-Has-More") === "true"); setSelected(chat);
      if (history) {
        setMessages(old => merge(old, history.data));
        // Keep the oldest cursor when a real-time refresh fetches the latest page.
        if (historyInitialized.current !== current) {
          historyInitialized.current = current;
          setBefore(history.headers.get("X-Before") || undefined);
          setMoreMessages(history.headers.get("X-Has-More") === "true");
        }
      }
      setError("");
    } catch (e) { if (request === requestNumber.current) setError((e as Error).message); }
    finally { if (request === requestNumber.current) setLoading(false); }
  };
  const loadOlder = async () => {
    if (!id || !before || olderLoading.current) return;
    const current = id; olderLoading.current = true; setOlderBusy(true);
    try {
      const result = await apiPage<Message[]>("/conversations/" + id + "/messages?before=" + before);
      if (current !== activeId.current) return;
      setMessages(old => merge(old, result.data));
      setBefore(result.headers.get("X-Before") || undefined);
      setMoreMessages(result.headers.get("X-Has-More") === "true");
    } catch (e) { toast((e as Error).message); }
    finally { olderLoading.current = false; setOlderBusy(false); }
  };
  useEffect(() => {
    setOfferOpen(params.get("offer") === "true"); setText(""); setOffer("");
    setMessages([]); setBefore(undefined); setMoreMessages(false); setSelected(undefined);
    historyInitialized.current = undefined;
  }, [id]);
  useEffect(() => {
    const timer = setTimeout(() => void load(), 200);
    return () => { clearTimeout(timer); requestNumber.current++; };
  }, [id, version, session.user?.id, page, search]);
  useEffect(() => {
    bottom.current?.scrollIntoView({ behavior: "smooth", block: "nearest" });
  }, [messages.at(-1)?.id, id]);
  const send = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    setBusy(true);
    try {
      await post("/conversations/" + id + "/messages", {
        text: offerOpen ? text || "Предлагаю свою цену за проект" : text,
        offer: offerOpen ? Number(offer) : null,
      });
      setText("");
      setOffer("");
      setOfferOpen(false);
      await load();
    } catch (e) {
      toast((e as Error).message);
    } finally {
      setBusy(false);
    }
  };
  const block = async () => {
    if (!selected) return;
    try {
      await post("/users/" + selected.other.id + "/block");
      await load();
      toast(
        selected.blocked
          ? "Пользователь разблокирован"
          : "Пользователь заблокирован для переписки",
      );
    } catch (e) {
      toast((e as Error).message);
    }
  };
  const support = async () => {
    try {
      const chat = await post("/conversations", {
        subject: "Вопрос по платформе",
      });
      nav("/messages/" + chat.id);
    } catch (e) {
      toast((e as Error).message);
    }
  };
  return (
    <div className="container messages-page">
      <div className="page-heading">
        <div>
          <span className="section-kicker">
            БОЛЬШИЕ ИДЕИ НАЧИНАЮТСЯ С РАЗГОВОРА
          </span>
          <h1>
            На связи<span className="blue-dot">.</span>
          </h1>
        </div>
        <Button variant="secondary" onClick={() => void support()}>
          <HelpCircle size={17} />
          Поддержка
        </Button>
      </div>
      <div className={"messenger " + (id ? "chat-selected" : "")}>
        <aside className="chat-list">
          <div className="chat-list-header">
            <h2>
              Сообщения <span>{chats.length}</span>
            </h2>
            <div className="chat-search">
              <Search size={16} />
              <input
                value={search}
                onChange={(e) => { setPage(1); setSearch(e.target.value); }}
                placeholder="Найти диалог"
                aria-label="Поиск диалогов"
              />
            </div>
          </div>
          {loading ? (
            <Loading />
          ) : chats.length === 0 ? (
            <Empty
              title="Всё начинается с «привет»"
              description="Напишите автору проекта или в поддержку."
            />
          ) : (
            <div className="chat-list-scroll">
              {chats
                .map((c) => (
                  <Link
                    className={
                      "chat-list-item " + (c.id === id ? "selected" : "")
                    }
                    key={c.id}
                    to={"/messages/" + c.id}
                  >
                    <Avatar
                      name={c.support ? "Поддержка" : c.other?.name || "Автор"}
                      src={c.support ? undefined : c.other?.avatarUrl}
                    />
                    <div>
                      <span>
                        <strong>
                          {c.support ? "Поддержка Anybyte" : c.other?.name}
                        </strong>
                        <small>
                          {new Date(c.updatedAt).toLocaleDateString("ru-RU", {
                            day: "numeric",
                            month: "short",
                          })}
                        </small>
                      </span>
                      <b>{c.subject}</b>
                      <p>{c.last || "Начните разговор"}</p>
                    </div>
                    {c.unread > 0 && <em>{c.unread}</em>}
                  </Link>
                ))}
            </div>
          )}
          <Pagination page={page} more={moreChats} onChange={setPage} />
        </aside>
        <div className="chat-pane">
          {error && <ErrorBox>{error}</ErrorBox>}
          {!selected ? (
            <Empty
              title="У каждого проекта есть история"
              description="Выберите диалог и познакомьтесь с ней."
            >
              <MessageSquare size={38} />
            </Empty>
          ) : (
            <>
              <div className="chat-heading">
                <button
                  className="icon-button back-to-chats"
                  onClick={() => nav("/messages")}
                  aria-label="Назад к диалогам"
                >
                  <ArrowLeftIcon />
                </button>
                {!selected.support && selected.other?.id ? (
                  <Link
                    className="chat-identity"
                    to={"/users/" + selected.other.id}
                    aria-label={"Открыть профиль: " + selected.other.name}
                  >
                    <Avatar name={selected.other.name} src={selected.other.avatarUrl} />
                    <div className="chat-identity-details">
                      <strong>{selected.other.name}</strong>
                      <span>Переписка по проекту</span>
                    </div>
                  </Link>
                ) : (
                  <div className="chat-identity">
                    <Avatar name={selected.other?.name || "Поддержка"} src={selected.other?.avatarUrl} />
                    <div className="chat-identity-details">
                      <strong>{selected.support ? "Поддержка Anybyte" : selected.other?.name}</strong>
                      <span>
                        {selected.support
                          ? "Обращение · " + (selected.status === "closed" ? "закрыто" : "открыто")
                          : "Переписка по проекту"}
                      </span>
                    </div>
                  </div>
                )}
                {!selected.support && (
                  <button
                    className={
                      "icon-button " + (selected.blocked ? "danger" : "")
                    }
                    onClick={() => void block()}
                    title={
                      selected.blocked
                        ? "Разблокировать"
                        : "Заблокировать пользователя"
                    }
                    aria-label={
                      selected.blocked
                        ? "Разблокировать пользователя"
                        : "Заблокировать пользователя"
                    }
                  >
                    <Ban size={18} />
                  </button>
                )}
              </div>
              {selected.project && (
                <Link
                  className="chat-project"
                  to={"/projects/" + selected.project.id}
                >
                  <div className="chat-project-cover">
                    <ProductArt kind={selected.project.cover} />
                  </div>
                  <div>
                    <small>Обсуждаете проект</small>
                    <strong>{selected.project.title}</strong>
                  </div>
                  <b>{money(selected.project.price)}</b>
                  <ArrowUpRight size={15} />
                </Link>
              )}
              <div className="chat-messages">
                <div className="chat-privacy">
                  <Lock size={12} />
                  {selected.support
                    ? "Это обращение доступно сотрудникам поддержки."
                    : "Переписка доступна участникам. При жалобе модератор увидит только выбранное сообщение."}
                </div>
                {moreMessages && <Button variant="secondary" disabled={olderBusy} onClick={() => void loadOlder()}>{olderBusy ? "Загружаем…" : "Более ранние сообщения"}</Button>}
                {messages.map((m, i) => (
                  <div
                    className={
                      "message-row " +
                      (m.senderId === session.user!.id ? "mine" : "")
                    }
                    key={m.id}
                  >
                    {(i === 0 ||
                      new Date(messages[i - 1].createdAt).toDateString() !==
                        new Date(m.createdAt).toDateString()) && (
                      <div className="message-date">{date(m.createdAt)}</div>
                    )}
                    <div className="message-bubble">
                      {m.offer != null && (
                        <div className="offer-card">
                          <span>
                            <Package size={16} />
                            Предложение цены
                          </span>
                          <strong>{money(m.offer)}</strong>
                          {m.accepted ? (
                            <span className="offer-accepted">
                              <CheckCircle2 size={14} />
                              Цена согласована
                            </span>
                          ) : (
                            selected.sellerId === session.user!.id &&
                            m.senderId !== session.user!.id &&
                            !selected.support && (
                              <button
                                onClick={async () => {
                                  try {
                                    await post("/messages/" + m.id + "/accept");
                                    setMessages(old => old.map(item => item.id === m.id ? { ...item, accepted: true } : item));
                                    await load();
                                    toast(
                                      "Цена согласована. Обсудите договор и передачу активов.",
                                    );
                                  } catch (e) {
                                    toast((e as Error).message);
                                  }
                                }}
                              >
                                Принять предложение <Check size={14} />
                              </button>
                            )
                          )}
                        </div>
                      )}
                      <p>{m.text}</p>
                      <div className="message-time">
                        <span>
                          {new Date(m.createdAt).toLocaleTimeString("ru-RU", {
                            hour: "2-digit",
                            minute: "2-digit",
                          })}
                        </span>
                        {m.senderId === session.user!.id ? (
                          <Check size={12} />
                        ) : (
                          <button
                            onClick={() => {
                              setReported(m);
                              setReason("");
                            }}
                            aria-label="Пожаловаться на сообщение"
                          >
                            <Flag size={11} />
                          </button>
                        )}
                      </div>
                    </div>
                  </div>
                ))}
                <div ref={bottom} />
              </div>
              <form className="chat-compose" onSubmit={send}>
                {selected.blocked || selected.status === "closed" ? (
                  <p className="muted">
                    {selected.blocked
                      ? "Переписка заблокирована. Снимите блокировку, чтобы продолжить."
                      : "Обращение закрыто."}
                  </p>
                ) : (
                  <>
                    {offerOpen && (
                      <div className="offer-input">
                        <span>Предложить цену</span>
                        <input
                          type="number"
                          required
                          min={1}
                          max={100000000}
                          value={offer}
                          onChange={(e) => setOffer(e.target.value)}
                          placeholder="Сумма, ₽"
                          aria-label="Предложенная цена"
                        />
                        <button
                          type="button"
                          className="icon-button"
                          onClick={() => setOfferOpen(false)}
                          aria-label="Отменить предложение"
                        >
                          <X size={16} />
                        </button>
                      </div>
                    )}
                    <div className="compose-row">
                      <textarea
                        maxLength={4000}
                        required={!offerOpen}
                        value={text}
                        onChange={(e) => setText(e.target.value)}
                        placeholder="Напишите что-нибудь хорошее…"
                        rows={1}
                        aria-label="Текст сообщения"
                        onKeyDown={(e) => {
                          if (
                            e.key === "Enter" &&
                            !e.shiftKey &&
                            !e.nativeEvent.isComposing
                          ) {
                            e.preventDefault();
                            e.currentTarget.form?.requestSubmit();
                          }
                        }}
                      />
                      <Button
                        type="submit"
                        disabled={busy || (!text.trim() && !offerOpen)}
                        aria-label="Отправить сообщение"
                      >
                        <Send size={18} />
                      </Button>
                    </div>
                    <div className="compose-footer">
                      {!selected.support &&
                        selected.project &&
                        selected.buyerId === session.user!.id && (
                          <button
                            type="button"
                            onClick={() => setOfferOpen(!offerOpen)}
                          >
                            <Package size={13} />
                            Предложить цену
                          </button>
                        )}
                      <span>
                        Enter — отправить · Shift + Enter — новая строка
                      </span>
                    </div>
                  </>
                )}
              </form>
            </>
          )}
        </div>
      </div>
      {reported && (
        <Modal
          title="Пожаловаться на сообщение"
          onClose={() => setReported(undefined)}
        >
          <div className="reported-message">{reported.text}</div>
          <p className="hint">
            Модератор получит это сообщение и причину жалобы. Остальная личная
            переписка ему недоступна.
          </p>
          <form
            className="form-stack"
            onSubmit={async (e) => {
              e.preventDefault();
              try {
                await post("/reports", { messageId: reported.id, reason });
                setReported(undefined);
                toast("Жалоба отправлена");
              } catch (e) {
                toast((e as Error).message);
              }
            }}
          >
            <textarea
              required
              minLength={3}
              maxLength={2000}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="Причина жалобы"
            />
            <Button type="submit">Отправить</Button>
          </form>
        </Modal>
      )}
    </div>
  );
}

function ArrowLeftIcon() {
  return <ArrowRight style={{ transform: "rotate(180deg)" }} size={18} />;
}
