export const money = (n: number) =>
  new Intl.NumberFormat("ru-RU").format(n) + " ₽";

export const date = (s?: string) =>
  s
    ? new Date(s).toLocaleDateString("ru-RU", {
        day: "numeric",
        month: "short",
        year: "numeric",
      })
    : "—";
