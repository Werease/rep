import { statusLabels } from "../constants";

export function Status({ status }: { status: string }) {
  return (
    <span className={"status status-" + status}>
      <i />
      {statusLabels[status] || status}
    </span>
  );
}
