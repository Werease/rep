import {
  ArrowUpRight,
  ChevronRight,
  Heart,
  LayoutDashboard,
  MessageSquare,
  Save,
  Sparkles,
} from "lucide-react";
import { useState } from "react";
import { Link } from "react-router-dom";
import { useApp } from "../../app/AppContext";
import { put } from "../../shared/api/client";
import { Avatar } from "../../shared/ui/Avatar";
import { Button } from "../../shared/ui/Button";
import { ErrorBox } from "../../shared/ui/Feedback";
import { GitHubConnection } from "../github/GitHubConnection";
import { AccountSecuritySection } from "./AccountSecuritySection";
import { AvatarEditor } from "./AvatarEditor";

export function ProfilePage() {
  const { session, refresh, toast } = useApp();
  const u = session.user!;
  const [name, setName] = useState(u.name),
    [bio, setBio] = useState(u.bio),
    [contacts, setContacts] = useState(u.contacts),
    [busy, setBusy] = useState(false),
    [error, setError] = useState("");
  return (
    <div className="container profile-page">
      <div className="page-heading">
        <div>
          <span className="section-kicker">ПОЗНАКОМИМСЯ ПОБЛИЖЕ</span>
          <h1>
            Ваш профиль<span className="blue-dot">.</span>
          </h1>
          <p>За хорошим кодом всегда стоят люди.</p>
        </div>
      </div>
      <div className="profile-layout">
        <aside className="profile-summary">
          <Avatar name={u.name} src={u.avatarUrl} size="large" />
          <AvatarEditor />
          <h2>{u.name}</h2>
          <p>{u.email}</p>
          <span className="tag">
            {u.role === "Owner"
              ? "Владелец платформы"
              : u.role === "Admin"
                ? "Администратор"
                : u.role === "Moderator"
                  ? "Модератор"
                  : "Участник платформы"}
          </span>
          <Link to={"/users/" + u.id} className="text-link">
            Открыть публичный профиль <ArrowUpRight size={14} />
          </Link>
          <div className="profile-quick-links">
            <Link to="/dashboard">
              <LayoutDashboard size={16} />
              Мои проекты
              <ChevronRight size={14} />
            </Link>
            <Link to="/favorites">
              <Heart size={16} />
              Избранное
              <ChevronRight size={14} />
            </Link>
            <Link to="/dashboard?tab=audits">
              <Sparkles size={16} />
              Мои аудиты
              <ChevronRight size={14} />
            </Link>
            <Link to="/messages">
              <MessageSquare size={16} />
              Сообщения
              <ChevronRight size={14} />
            </Link>
          </div>
        </aside>
        <div>
          <section className="form-section">
            <h2>Немного о вас</h2>
            <p className="muted">
              Имя, описание и контакты будут видны в публичном профиле.
            </p>
            {error && <ErrorBox>{error}</ErrorBox>}
            <form
              className="form-stack"
              onSubmit={async (e) => {
                e.preventDefault();
                setBusy(true);
                setError("");
                try {
                  await put("/profile", { name, bio, contacts });
                  await refresh();
                  toast("Профиль обновлён");
                } catch (e) {
                  setError((e as Error).message);
                } finally {
                  setBusy(false);
                }
              }}
            >
              <label>
                Имя
                <input
                  required
                  minLength={2}
                  maxLength={100}
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                />
              </label>
              <label>
                О себе
                <textarea
                  maxLength={2000}
                  rows={4}
                  value={bio}
                  onChange={(e) => setBio(e.target.value)}
                  placeholder="Что вы создаёте? Какой проект хотите найти?"
                />
              </label>
              <label>
                Публичные контакты
                <input
                  maxLength={500}
                  value={contacts}
                  onChange={(e) => setContacts(e.target.value)}
                  placeholder="Telegram, сайт или рабочий email"
                />
              </label>
              <Button type="submit" disabled={busy}>
                <Save size={16} />
                {busy ? "Сохраняем…" : "Сохранить изменения"}
              </Button>
            </form>
          </section>
          <GitHubConnection />
          <AccountSecuritySection />
        </div>
      </div>
    </div>
  );
}
