/** Subset of Node's built-in SQLite API used with the project's Node 20 types. */
declare module "node:sqlite" {
  export class DatabaseSync {
    constructor(path: string, options?: { readOnly?: boolean });
    prepare(sql: string): {
      get(...values: (string | number | null)[]): Record<string, unknown> | undefined;
    };
    close(): void;
  }
}
