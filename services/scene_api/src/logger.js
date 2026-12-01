// Logs event names, status codes and durations only.
// Callers must never pass request bodies, coordinates or other user input.
export function createLogger(write = (line) => console.log(line)) {
  const emit = (level, event, fields = {}) => {
    write(JSON.stringify({ time: new Date().toISOString(), level, event, ...fields }));
  };
  return {
    info: (event, fields) => emit("info", event, fields),
    warn: (event, fields) => emit("warn", event, fields),
  };
}
