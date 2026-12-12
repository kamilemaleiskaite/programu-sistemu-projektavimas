import { useState, type FormEvent } from "react";
import { session, validateDisplayName } from "@core/session";
import { DISPLAY_NAME_MAX } from "@core/types";
import { Button } from "@shared/ui/Button";
import { TextInput } from "@shared/ui/TextInput";

export function JoinPage({ onJoin }: { onJoin: (displayName: string) => void }) {
  const [name, setName] = useState(() => session.load());
  const [error, setError] = useState<string | null>(null);

  function submit(event: FormEvent) {
    event.preventDefault();
    const problem = validateDisplayName(name);
    if (problem) {
      setError(problem);
      return;
    }
    const trimmed = name.trim();
    session.save(trimmed);
    onJoin(trimmed);
  }

  return (
    <main className="join">
      <form className="join-card" onSubmit={submit} noValidate>
        <div className="brand">
          <span className="brand-mark">T</span>
          <span>TeamChat</span>
        </div>
        <h1>Join the chat</h1>
        <p className="muted">Pick a name the others will see. No account needed.</p>
        <TextInput
          name="display_name"
          label="Display name"
          autoFocus
          autoComplete="nickname"
          maxLength={DISPLAY_NAME_MAX}
          value={name}
          error={error}
          onChange={(e) => {
            setName(e.target.value);
            setError(null);
          }}
        />
        <Button type="submit">Join</Button>
      </form>
    </main>
  );
}
