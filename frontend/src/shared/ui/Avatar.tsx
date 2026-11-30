const HUES = [210, 160, 25, 280, 340, 120, 45, 190];

function hueFor(name: string): number {
  let hash = 0;
  for (const ch of name) hash = (hash * 31 + ch.charCodeAt(0)) | 0;
  return HUES[Math.abs(hash) % HUES.length];
}

export function Avatar({ name, size = 36 }: { name: string; size?: number }) {
  const initials = name.trim().slice(0, 2).toUpperCase() || "?";
  return (
    <span
      className="avatar"
      aria-hidden="true"
      style={{ width: size, height: size, fontSize: size * 0.4, background: `hsl(${hueFor(name)} 55% 45%)` }}
    >
      {initials}
    </span>
  );
}
