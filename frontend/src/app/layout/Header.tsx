import {
  ArrowUpRight,
  Bell,
  ChevronDown,
  Heart,
  LayoutDashboard,
  LogOut,
  Menu,
  MessageSquare,
  Plus,
  Shield,
  UserRound,
  X,
} from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { Link, NavLink, useLocation, useNavigate } from "react-router-dom";
import type { Notification } from "../../features/messages/types";
import { api, post } from "../../shared/api/client";
import { Avatar } from "../../shared/ui/Avatar";
import { Brand } from "../../shared/ui/Brand";
import { useApp } from "../AppContext";

export function Header() {
  const { session, refresh, version, favorites, auth, toast } = useApp();
  const [menu, setMenu] = useState(false),
    [dropdown, setDropdown] = useState(false),
    [notifications, setNotifications] = useState(false),
    [activity, setActivity] = useState<{
      unread: number;
      notifications: Notification[];
    }>({ unread: 0, notifications: [] });
  const notificationsRef = useRef<HTMLDivElement>(null);
  const accountRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!notifications && !dropdown) return;
    const closeOutside = (event: PointerEvent) => {
      if (!(event.target instanceof Node)) return;
      if (!notificationsRef.current?.contains(event.target))
        setNotifications(false);
      if (!accountRef.current?.contains(event.target)) setDropdown(false);
    };
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key !== "Escape") return;
      const active = notifications ? notificationsRef : accountRef;
      setNotifications(false);
      setDropdown(false);
      active.current?.querySelector<HTMLButtonElement>("button")?.focus();
    };
    document.addEventListener("pointerdown", closeOutside);
    document.addEventListener("keydown", closeOnEscape);
    return () => {
      document.removeEventListener("pointerdown", closeOutside);
      document.removeEventListener("keydown", closeOnEscape);
    };
  }, [notifications, dropdown]);
  const loc = useLocation();
  const nav = useNavigate();
  useEffect(() => {
    setMenu(false);
    setDropdown(false);
    setNotifications(false);
  }, [loc.pathname]);
  useEffect(() => {
    if (!session.user) {
      setActivity({ unread: 0, notifications: [] });
      return;
    }
    api("/activity")
      .then(setActivity)
      .catch(() => {});
  }, [session.user?.id, version]);
  const logout = async () => {
    try {
      await post("/auth/logout");
      await refresh();
      setDropdown(false);
      nav("/");
    } catch (e) {
      toast((e as Error).message);
    }
  };
  return (
    <>
      <header className="header">
        <div className="container header-inner">
          <Link to="/" className="logo-link" aria-label="Anybyte — на главную">
            <Brand />
          </Link>
          <nav className="desktop-nav" aria-label="Основная навигация">
            <NavLink to="/catalog">Каталог проектов</NavLink>
            <NavLink to="/how-it-works">Как это работает</NavLink>
          </nav>
          <div className="header-actions">
            <Link
              to="/favorites"
              className="icon-button desktop-action"
              aria-label={`Избранное: ${favorites.length}`}
            >
              <Heart size={20} />
              {favorites.length > 0 && <span className="dot" />}
            </Link>
            {session.user ? (
              <>
                <Link
                  to="/messages"
                  className="icon-button desktop-action"
                  aria-label="Сообщения"
                >
                  <MessageSquare size={20} />
                  {activity.unread > 0 && (
                    <span className="notification-count">
                      {activity.unread}
                    </span>
                  )}
                </Link>
                <div className="dropdown-wrap" ref={notificationsRef}>
                  <button
                    className="icon-button desktop-action"
                    onClick={() => {
                      setNotifications(!notifications);
                      if (!notifications)
                        void post("/notifications/read").then(() =>
                          setActivity((a) => ({
                            ...a,
                            notifications: a.notifications.map((n) => ({
                              ...n,
                              read: true,
                            })),
                          })),
                        );
                    }}
                    aria-label="Уведомления"
                  >
                    <Bell size={20} />
                    {activity.notifications.some((n) => !n.read) && (
                      <span className="dot" />
                    )}
                  </button>
                  {notifications && (
                    <div className="dropdown notifications">
                      <strong>Уведомления</strong>
                      {activity.notifications.length ? (
                        activity.notifications.slice(0, 8).map((n) => (
                          <Link key={n.id} to={n.link}>
                            {n.text}
                          </Link>
                        ))
                      ) : (
                        <p>Пока всё спокойно</p>
                      )}
                    </div>
                  )}
                </div>
                <div className="dropdown-wrap" ref={accountRef}>
                  <button
                    className="account-button"
                    onClick={() => setDropdown(!dropdown)}
                    aria-label="Меню аккаунта"
                    aria-expanded={dropdown}
                  >
                    <Avatar name={session.user.name} src={session.user.avatarUrl} />
                    <ChevronDown size={13} />
                  </button>
                  {dropdown && (
                    <div className="dropdown account-menu">
                      <strong>{session.user.name}</strong>
                      <Link to="/dashboard">
                        <LayoutDashboard size={16} />
                        Мои проекты
                      </Link>
                      <Link to="/profile">
                        <UserRound size={16} />
                        Профиль
                      </Link>
                      <Link to="/messages">
                        <MessageSquare size={16} />
                        Сообщения
                      </Link>
                      {["Owner", "Admin", "Moderator"].includes(
                        session.user.role || "",
                      ) && (
                        <Link to="/admin">
                          <Shield size={16} />
                          Модерация
                        </Link>
                      )}
                      <button onClick={() => void logout()}>
                        <LogOut size={16} />
                        Выйти
                      </button>
                    </div>
                  )}
                </div>
              </>
            ) : (
              <button
                className="login-button desktop-action"
                onClick={() => auth()}
              >
                Войти
              </button>
            )}
            <Link
              to="/projects/new"
              className="button header-publish"
              aria-label="Продать проект"
            >
              <Plus size={17} />
              <span>Продать проект</span>
            </Link>
            <button
              className="icon-button mobile-menu-toggle"
              onClick={() => setMenu(!menu)}
              aria-label="Открыть меню"
              aria-expanded={menu}
            >
              {menu ? <X /> : <Menu />}
            </button>
          </div>
        </div>
        {menu && (
          <nav className="mobile-nav">
            <NavLink to="/catalog">Каталог проектов</NavLink>
            <NavLink to="/how-it-works">Как это работает</NavLink>
            <NavLink to="/favorites">Избранное</NavLink>
            <NavLink to="/messages">Сообщения</NavLink>
            {session.user ? (
              <>
                <NavLink to="/dashboard">Мои проекты</NavLink>
                <NavLink to="/profile">Профиль</NavLink>
                {["Owner", "Admin", "Moderator"].includes(
                  session.user.role || "",
                ) && <NavLink to="/admin">Модерация</NavLink>}
                <button onClick={() => void logout()}>Выйти</button>
              </>
            ) : (
              <button onClick={() => auth()}>Войти</button>
            )}
          </nav>
        )}
      </header>
    </>
  );
}
