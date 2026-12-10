let csrf = "";

export const setCsrf = (value: string) => {
  csrf = value;
};

export async function api<T = any>(
  url: string,
  options: RequestInit = {},
  receiveHeaders?: (headers: Headers) => void,
): Promise<T> {
  const headers: Record<string, string> = {
    "X-CSRF-TOKEN": csrf,
    ...(options.headers as Record<string, string>),
  };
  if (options.body && !(options.body instanceof FormData))
    headers["Content-Type"] = "application/json";
  const response = await fetch("/api" + url, {
    ...options,
    headers,
    credentials: "same-origin",
  });
  if (!response.ok) {
    let message =
      response.status === 429
        ? "Слишком много запросов. Попробуйте через минуту."
        : response.status === 401
          ? "Войдите в аккаунт."
          : "Не удалось выполнить запрос";
    try {
      const body = await response.json();
      message = body.error || message;
      if (body.code === "account_banned")
        window.dispatchEvent(new Event("anybyte:account-banned"));
    } catch {}
    throw new Error(message);
  }
  if (response.status === 204 || response.headers.get("content-length") === "0")
    return undefined as T;
  receiveHeaders?.(response.headers);
  const text = await response.text();
  return text ? JSON.parse(text) : undefined;
}

export async function apiPage<T>(url: string, options: RequestInit = {}) {
  let headers = new Headers();
  const data = await api<T>(url, options, value => { headers = value; });
  return { data, headers };
}

export const post = <T = any>(url: string, body?: unknown) =>
  api<T>(url, {
    method: "POST",
    body: body === undefined ? undefined : JSON.stringify(body),
  });

export const put = <T = any>(url: string, body: unknown) =>
  api<T>(url, { method: "PUT", body: JSON.stringify(body) });

export const upload = async (url: string, file: File) => {
  const data = new FormData();
  data.append("file", file);
  return api(url, { method: "POST", body: data });
};
