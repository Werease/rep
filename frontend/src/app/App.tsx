import {
  HttpTransportType,
  HubConnectionBuilder,
  LogLevel,
} from "@microsoft/signalr";
import { ArrowRight, CheckCircle2, X } from "lucide-react";
import { useCallback, useEffect, useRef, useState } from "react";
import { Link, Route, Routes, useLocation } from "react-router-dom";
import { AuthModal } from "../features/account/AuthModal";
import { BanScreen } from "../features/account/BanScreen";
import { EmailLoginPage } from "../features/account/EmailLoginPage";
import { ProfilePage } from "../features/account/ProfilePage";
import { Protected } from "../features/account/Protected";
import { PublicProfile } from "../features/account/PublicProfile";
import type { Session } from "../features/account/types";
import { AdminPage } from "../features/admin/AdminPage";
import { Catalog } from "../features/catalog/Catalog";
import { Home } from "../features/catalog/Home";
import { HowItWorks } from "../features/catalog/HowItWorks";
import { Dashboard } from "../features/dashboard/Dashboard";
import { GitHubResultPage } from "../features/github/GitHubResultPage";
import { Messages } from "../features/messages/Messages";
import { Editor } from "../features/projects/ProjectEditor";
import { ProjectPage } from "../features/projects/ProjectPage";
import type { Project } from "../features/projects/types";
import { api, post, setCsrf } from "../shared/api/client";
import { Brand } from "../shared/ui/Brand";
import { Empty } from "../shared/ui/Feedback";
import { AppContext } from "./AppContext";
import { Footer } from "./layout/Footer";
import { Header } from "./layout/Header";
import { CookieNotice } from "./layout/CookieNotice";

const initial: Session = {
  user: null,
  csrf: "",
  demo: false,
  githubConfigured: false,
  aiConfigured: false,
};

export default function App() {
  const [session, setSession] = useState<Session>(initial),
    [favorites, setFavorites] = useState<string[]>([]),
    [version, setVersion] = useState(0),
    [authOpen, setAuthOpen] = useState(false),
    [toastText, setToastText] = useState(""),
    [sessionError, setSessionError] = useState("");
  const pending = useRef<(() => void) | undefined>(undefined);
  const location = useLocation();
  const refresh = useCallback(async () => {
    try {
      const s = await api<Session>("/session");
      setCsrf(s.csrf);
      setSession(s);
      setSessionError("");
      setVersion((v) => v + 1);
      setFavorites(
        s.user && !s.user.blocked ? await api<string[]>("/favorites") : [],
      );
      return s;
    } catch (e) {
      setSessionError((e as Error).message);
    }
  }, []);
  const syncSession = useCallback(async () => {
    try {
      const s = await api<Session>("/session");
      setCsrf(s.csrf);
      setSession(s);
      setSessionError("");
    } catch {
      /* Keep the current session during a temporary network failure. */
    }
  }, []);
  useEffect(() => {
    const visible = () => {
      if (document.visibilityState === "visible") void syncSession();
    };
    window.addEventListener("anybyte:account-banned", syncSession);
    window.addEventListener("focus", visible);
    document.addEventListener("visibilitychange", visible);
    const timer = session.user ? setInterval(visible, 15000) : undefined;
    return () => {
      window.removeEventListener("anybyte:account-banned", syncSession);
      window.removeEventListener("focus", visible);
      document.removeEventListener("visibilitychange", visible);
      clearInterval(timer);
    };
  }, [session.user?.id, syncSession]);
  useEffect(() => {
    void refresh();
  }, [refresh]);
  useEffect(() => {
    window.scrollTo({ top: 0, behavior: "instant" });
  }, [location.pathname]);
  useEffect(() => {
    if (!toastText) return;
    const timer = setTimeout(() => setToastText(""), 4500);
    return () => clearTimeout(timer);
  }, [toastText]);
  useEffect(() => {
    if (!session.user || session.user.blocked) return;
    const conn = new HubConnectionBuilder()
      .withUrl("/hubs/chat", {
        transport: HttpTransportType.WebSockets,
        skipNegotiation: true,
      })
      .withAutomaticReconnect([0, 1500, 4000, 10000, 30000])
      .configureLogging(LogLevel.Error)
      .build();
    conn.on("refresh", () => {
      setVersion((v) => v + 1);
      void syncSession();
    });
    conn.onreconnected(() => setVersion((v) => v + 1));
    let stopped = false;
    const start = async () => {
      try {
        await conn.start();
      } catch {
        if (!stopped)
          setTimeout(() => {
            if (!stopped) void start();
          }, 5000);
      }
    };
    void start();
    return () => {
      stopped = true;
      void conn.stop();
    };
  }, [session.user?.id, session.user?.blocked, syncSession]);
  const toast = useCallback((text: string) => setToastText(text), []);
  const auth = useCallback((action?: () => void) => {
    pending.current = action;
    setAuthOpen(true);
  }, []);
  const run = (action: () => void) => {
    if (session.user) action();
    else auth(action);
  };
  const toggleFavorite = (p: Project) =>
    run(async () => {
      try {
        const result = await post("/projects/" + p.id + "/favorite");
        setFavorites((f) =>
          result.favorite ? [...f, p.id] : f.filter((id) => id !== p.id),
        );
        toast(
          result.favorite
            ? "Проект добавлен в избранное"
            : "Проект убран из избранного",
        );
      } catch (e) {
        toast((e as Error).message);
      }
    });
  return (
    <AppContext.Provider
      value={{
        session,
        refresh,
        version,
        favorites,
        toggleFavorite,
        toast,
        auth,
        run,
      }}
    >
      <a className="skip-link" href="#main">
        К содержимому
      </a>
      {session.user?.blocked ? (
        <header className="ban-header container">
          <Brand />
        </header>
      ) : (
        <Header />
      )}
      {sessionError && (
        <div className="connection-error">
          Сервер недоступен: {sessionError}. Проверьте запуск API и{" "}
          <button onClick={() => void refresh()}>повторите подключение</button>.
        </div>
      )}
      <main id="main">
        {session.user?.blocked ? (
          <BanScreen
            user={session.user}
            refresh={refresh}
            logout={async () => {
              await post("/auth/logout");
              await refresh();
            }}
          />
        ) : (
          <Routes key={session.user?.id || "guest"}>
            <Route path="/" element={<Home />} />
            <Route path="/catalog" element={<Catalog />} />
            <Route path="/favorites" element={<Catalog favoritesOnly />} />
            <Route path="/how-it-works" element={<HowItWorks />} />
            <Route path="/github/result" element={<GitHubResultPage />} />
            <Route path="/auth/email" element={<EmailLoginPage />} />
            <Route
              path="/projects/new"
              element={
                <Protected>
                  <Editor />
                </Protected>
              }
            />
            <Route
              path="/projects/:id/edit"
              element={
                <Protected>
                  <Editor />
                </Protected>
              }
            />
            <Route path="/projects/:id" element={<ProjectPage />} />
            <Route
              path="/dashboard"
              element={
                <Protected>
                  <Dashboard />
                </Protected>
              }
            />
            <Route
              path="/profile"
              element={
                <Protected>
                  <ProfilePage />
                </Protected>
              }
            />
            <Route path="/users/:id" element={<PublicProfile />} />
            <Route
              path="/messages/:id?"
              element={
                <Protected>
                  <Messages />
                </Protected>
              }
            />
            <Route
              path="/admin"
              element={
                <Protected>
                  <AdminPage />
                </Protected>
              }
            />
            <Route
              path="*"
              element={
                <div className="container">
                  <Empty
                    title="Эта страница потерялась"
                    description="А следующий хороший проект — ещё нет."
                  >
                    <Link className="button" to="/catalog">
                      В каталог <ArrowRight size={16} />
                    </Link>
                  </Empty>
                </div>
              }
            />
          </Routes>
        )}
      </main>
      {!session.user?.blocked && <Footer />}
      <CookieNotice />
      {authOpen && (
        <AuthModal
          onClose={() => {
            setAuthOpen(false);
            pending.current = undefined;
          }}
          onSuccess={async () => {
            const updated = await refresh();
            setAuthOpen(false);
            if (updated?.user && !updated.user.blocked) pending.current?.();
            pending.current = undefined;
          }}
        />
      )}
      {toastText && (
        <div className="toast" role="status">
          <CheckCircle2 size={18} />
          {toastText}
          <button onClick={() => setToastText("")} aria-label="Закрыть">
            <X size={15} />
          </button>
        </div>
      )}
    </AppContext.Provider>
  );
}
