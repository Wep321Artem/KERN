let generation = 0;

export function beginAuthSuccess() {
  const id = ++generation;
  window.dispatchEvent(new CustomEvent("lint-auth-success", { detail: id }));
}

export function cancelAuthSuccess() {
  generation += 1;
  window.dispatchEvent(new Event("lint-auth-cancel"));
}

export function authGeneration() {
  return generation;
}
