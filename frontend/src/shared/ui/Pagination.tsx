import { Button } from "./Button";

export function Pagination({ page, more, onChange }: {
  page: number; more: boolean; onChange: (page: number) => void;
}) {
  if (page === 1 && !more) return null;
  return <nav className="pagination" aria-label="Страницы списка">
    <Button variant="secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>Назад</Button>
    <span aria-live="polite">Страница {page}</span>
    <Button variant="secondary" disabled={!more} onClick={() => onChange(page + 1)}>Далее</Button>
  </nav>;
}
