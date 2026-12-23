interface Me {
  id: number;
  actorType: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string | null;
}

interface Book {
  id: number;
  title: string;
  quantity: number;
  genreId: number;
  genre: string;
  authorId: number;
  author: string;
}

interface Genre {
  id: number;
  title: string;
}
interface Author {
  id: number;
  firstName: string;
  lastName: string;
}

interface Client {
  id: number;
  firstName: string;
  lastName: string;
  phoneNumber: string;
  email: string;
}

interface Employee {
  id: number;
  firstName: string;
  lastName: string;
  phoneNumber: string;
  email: string;
  inn: string;
  role: string;
}

interface BookRequest {
  id: number;
  clientId: number;
  clientName: string;
  bookId: number;
  bookTitle: string;
  quantity: number;
  status: number;
  createdAt: string;
}

interface BookLoan {
  id: number;
  clientId: number;
  clientName: string;
  bookId: number;
  bookTitle: string;
  quantity: number;
  employeeId: number;
  employeeName: string;
  issuedAt: string;
  returnedAt: string | null;
}

const STATUS_LABELS = [
  "Ожидает",
  "Одобрен",
  "Отклонён",
  "Отменён",
  "Возвращён",
];

let me: Me | null = null;
let tab = "";
let bannerTimer: number | undefined;
let bookFormOpen = false;
let editingBookId = 0;
let requestStatusFilter = "";
let loansClientId = 0;
const bookFilters = {
  search: "",
  genreId: 0,
  authorId: 0,
  sortBy: "title",
  sortDir: "asc",
};

const $ = (id: string) => document.getElementById(id) as HTMLElement;

function esc(value: unknown): string {
  return String(value ?? "").replace(
    /[&<>"']/g,
    (c) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[
      c
      ]!,
  );
}

const fmtDate = (value: string | null) =>
  value ? new Date(value).toLocaleString("ru-RU") : "—";

const field = (form: HTMLFormElement, name: string) =>
  (form.elements.namedItem(name) as HTMLInputElement).value;

const opt = (value: string | number, label: string, selected: boolean) =>
  `<option value="${value}" ${selected ? "selected" : ""}>${esc(label)}</option>`;

function banner(message: string, isError = true): void {
  const el = $("banner");
  el.textContent = message;
  el.className = isError ? "banner error" : "banner ok";
  el.hidden = false;
  window.clearTimeout(bannerTimer);
  bannerTimer = window.setTimeout(() => {
    el.hidden = true;
  }, 5000);
}

async function api<T>(path: string, options: RequestInit = {}): Promise<T> {
  const res = await fetch(path, {
    headers: { "Content-Type": "application/json" },
    ...options,
  });
  const text = (await res.text()).trim();
  if (!res.ok) {
    let message = `Ошибка ${res.status}`;
    try {
      const problem: { detail?: string; title?: string } | null =
        text ? JSON.parse(text) : null;
      message = problem?.detail || problem?.title || message;
    } catch { }
    throw new Error(message);
  }
  if (!text) return undefined as unknown as T; // 204 / пустое тело
  return JSON.parse(text) as T;
}

async function act(task: () => Promise<void>, message: string): Promise<void> {
  try {
    await task();
    banner(message, false);
    await showTab();
  } catch (e) {
    banner((e as Error).message);
  }
}

async function start(): Promise<void> {
  try {
    me = await api<Me>("/api/auth/me");
  } catch {
    me = null;
  }
  $("logout-btn").addEventListener("click", () => void logout());
  render();
}

async function logout(): Promise<void> {
  try {
    await api("/api/auth/logout", { method: "POST" });
  } catch (e) {
    banner((e as Error).message);
  }
  me = null;
  tab = "";
  render();
}

function render(): void {
  const header = $("header");
  const nav = $("nav");
  if (!me) {
    header.hidden = true;
    nav.innerHTML = "";
    renderLogin();
    return;
  }
  header.hidden = false;
  $("user-info").textContent = `${me.firstName} ${me.lastName} · ${me.role}`;

  const tabs = tabsForRole();
  if (!tabs.some((t) => t.id === tab)) tab = tabs[0].id;
  nav.innerHTML = tabs
    .map(
      (t) =>
        `<button class="tab ${t.id === tab ? "active" : ""}" data-tab="${t.id}">${t.label}</button>`,
    )
    .join("");
  nav.querySelectorAll<HTMLButtonElement>(".tab").forEach((btn) =>
    btn.addEventListener("click", () => {
      tab = btn.dataset.tab!;
      loansClientId = 0;
      render();
    }),
  );
  void showTab();
}

function tabsForRole(): { id: string; label: string }[] {
  if (me!.role === "Client") {
    return [
      { id: "books", label: "Доступные книги" },
      { id: "my-requests", label: "Мои запросы" },
      { id: "my-loans", label: "Мои книги на руках" },
    ];
  }
  const tabs = [
    { id: "clients", label: "Клиенты" },
    { id: "books", label: "Книги" },
    { id: "free-books", label: "Свободные" },
    { id: "active-loans", label: "На руках" },
    { id: "requests", label: "Запросы" },
  ];
  if (me!.role === "Admin")
    tabs.push({ id: "employees", label: "Сотрудники" });
  return tabs;
}

async function showTab(): Promise<void> {
  try {
    switch (tab) {
      case "books":
        await viewBooks(me!.role !== "Client");
        break;
      case "free-books":
        await viewBooks(true);
        break;
      case "my-requests":
        await viewMyRequests();
        break;
      case "my-loans":
        await viewMyLoans();
        break;
      case "clients":
        await viewClients();
        break;
      case "requests":
        await viewRequests();
        break;
      case "active-loans":
        await viewActiveLoans();
        break;
      case "employees":
        await viewEmployees();
        break;
      default:
        $("main").innerHTML = "";
    }
  } catch (e) {
    banner((e as Error).message);
  }
}

function renderLogin(): void {
  $("main").innerHTML = `
    <div class="card login-card">
      <h1>Вход в библиотеку</h1>
      <form id="login-form">
        <label>Email <input type="email" name="email" required autofocus></label>
        <label>Пароль <input type="password" name="password" required></label>
        <button class="btn" type="submit">Войти</button>
      </form>
      <p class="hint">SUS-аккаунты:</p>
      <p class="hint">client@test.sus, employee@test.sus, admin@test.sus:</p>
      <p class="hint">Password123!</p>
    </div>`;

  $("login-form").addEventListener("submit", (event) => {
    event.preventDefault();
    const form = event.target as HTMLFormElement;
    const body = JSON.stringify({
      email: field(form, "email"),
      password: field(form, "password"),
    });
    void (async () => {
      try {
        me = await api<Me>("/api/auth/login", { method: "POST", body });
        tab = "";
        render();
        banner(`Здравствуйте, ${me.firstName}!`, false);
      } catch (e) {
        banner((e as Error).message);
      }
    })();
  });
}

function booksFilterHtml(genres: Genre[], authors: Author[]): string {
  return `
    <form class="filters" id="books-filter">
      <label>Поиск по названию
        <input name="search" placeholder="Название..." value="${esc(bookFilters.search)}"></label>
      <label>Жанр
        <select name="genreId">${opt(0, "Все жанры", bookFilters.genreId === 0)}
          ${genres.map((g) => opt(g.id, g.title, g.id === bookFilters.genreId)).join("")}
        </select></label>
      <label>Автор
        <select name="authorId">${opt(0, "Все авторы", bookFilters.authorId === 0)}
          ${authors.map((a) => opt(a.id, a.lastName + " " + a.firstName, a.id === bookFilters.authorId)).join("")}
        </select></label>
      <label>Сортировка
        <select name="sortBy">
          ${opt("title", "по названию", bookFilters.sortBy === "title")}
          ${opt("author", "по автору", bookFilters.sortBy === "author")}
          ${opt("quantity", "по количеству", bookFilters.sortBy === "quantity")}
        </select></label>
      <label>Направление
        <select name="sortDir">
          ${opt("asc", "по возрастанию", bookFilters.sortDir === "asc")}
          ${opt("desc", "по убыванию", bookFilters.sortDir === "desc")}
        </select></label>
      <button class="btn" type="submit">Применить</button>
    </form>`;
}

function bookRow(b: Book, isClient: boolean, isAdmin: boolean): string {
  let actions = "";
  if (isClient) {
    actions = `<div class="row-actions">
        <input type="number" id="qty-${b.id}" min="1" value="1">
        <button class="btn btn-small" data-req="${b.id}">Оставить запрос</button>
      </div>`;
  } else if (isAdmin) {
    actions = `<div class="row-actions">
        <button class="btn btn-small btn-ghost" data-edit="${b.id}">Изменить</button>
        <button class="btn btn-small btn-danger" data-del="${b.id}">Удалить</button>
      </div>`;
  }
  return `<tr>
      <td>${esc(b.title)}</td>
      <td>${esc(b.genre)}</td>
      <td>${esc(b.author)}</td>
      <td>${b.quantity}</td>
      <td>${actions}</td>
    </tr>`;
}

async function viewBooks(availableOnly: boolean): Promise<void> {
  const params = new URLSearchParams();
  if (bookFilters.search) params.set("search", bookFilters.search);
  if (bookFilters.genreId) params.set("genreId", String(bookFilters.genreId));
  if (bookFilters.authorId)
    params.set("authorId", String(bookFilters.authorId));
  if (availableOnly) params.set("availableOnly", "true");
  params.set("sortBy", bookFilters.sortBy);
  params.set("sortDir", bookFilters.sortDir);

  const [books, genres, authors] = await Promise.all([
    api<Book[]>(`/api/books?${params.toString()}`),
    api<Genre[]>("/api/genres"),
    api<Author[]>("/api/authors"),
  ]);

  const isClient = me!.role === "Client";
  const isAdmin = me!.role === "Admin";
  const rows = books.map((b) => bookRow(b, isClient, isAdmin)).join("");

  $("main").innerHTML = `
    <h2>${availableOnly ? "Доступные книги" : "Все книги"}</h2>
    ${booksFilterHtml(genres, authors)}
    ${isAdmin ? `<p><button class="btn" id="book-add" type="button">＋ Добавить книгу</button></p>` : ""}
    <div id="book-form-slot"></div>
    ${books.length
      ? `<table>
          <thead><tr><th>Название</th><th>Жанр</th><th>Автор</th><th>Свободно</th><th></th></tr></thead>
          <tbody>${rows}</tbody></table>`
      : `<div class="card empty">Книг не найдено.</div>`
    }`;

  $("books-filter").addEventListener("submit", (event) => {
    event.preventDefault();
    const form = event.target as HTMLFormElement;
    bookFilters.search = field(form, "search").trim();
    bookFilters.genreId = Number(field(form, "genreId"));
    bookFilters.authorId = Number(field(form, "authorId"));
    bookFilters.sortBy = field(form, "sortBy");
    bookFilters.sortDir = field(form, "sortDir");
    void showTab();
  });

  document.querySelectorAll<HTMLButtonElement>("[data-req]").forEach((btn) =>
    btn.addEventListener("click", () => {
      const bookId = Number(btn.dataset.req);
      const quantity = Number(($(`qty-${bookId}`) as HTMLInputElement).value);
      const body = JSON.stringify({ bookId, quantity });
      void act(async () => {
        await api("/api/requests", { method: "POST", body });
      }, "Запрос создан и ожидает одобрения сотрудником.");
    }),
  );

  if (isAdmin) {
    $("book-add").addEventListener("click", () => {
      bookFormOpen = true;
      editingBookId = 0;
      renderBookForm(genres, authors, null);
    });

    document.querySelectorAll<HTMLButtonElement>("[data-edit]").forEach((btn) =>
      btn.addEventListener("click", () => {
        const book = books.find((b) => b.id === Number(btn.dataset.edit))!;
        bookFormOpen = true;
        editingBookId = book.id;
        renderBookForm(genres, authors, book);
      }),
    );

    document.querySelectorAll<HTMLButtonElement>("[data-del]").forEach((btn) =>
      btn.addEventListener("click", () => {
        const book = books.find((b) => b.id === Number(btn.dataset.del))!;
        if (!window.confirm(`Удалить книгу «${book.title}»?`)) return;
        void act(async () => {
          await api(`/api/books/${book.id}`, { method: "DELETE" });
        }, "Книга удалена.");
      }),
    );

    if (bookFormOpen) {
      renderBookForm(
        genres,
        authors,
        editingBookId
          ? (books.find((b) => b.id === editingBookId) ?? null)
          : null,
      );
    }
  }
}

function renderBookForm(
  genres: Genre[],
  authors: Author[],
  book: Book | null,
): void {
  $("book-form-slot").innerHTML = `
    <form class="card" id="book-form">
      <h3>${book ? `Редактирование: ${esc(book.title)}` : "Новая книга"}</h3>
      <label>Название <input name="title" required value="${esc(book?.title ?? "")}"></label>
      <label>Жанр
        <select name="genreId">
          ${genres.map((g) => opt(g.id, g.title, g.id === (book?.genreId ?? 0))).join("")}
        </select></label>
      <label>Автор
        <select name="authorId">
          ${authors.map((a) => opt(a.id, a.lastName + " " + a.firstName, a.id === (book?.authorId ?? 0))).join("")}
        </select></label>
      <label>Количество <input name="quantity" type="number" min="0" required value="${book?.quantity ?? 1}"></label>
      <button class="btn" type="submit">Сохранить</button>
      <button class="btn btn-ghost" type="button" id="book-cancel">Отмена</button>
    </form>`;

  $("book-cancel").addEventListener("click", () => {
    bookFormOpen = false;
    editingBookId = 0;
    $("book-form-slot").innerHTML = "";
  });

  $("book-form").addEventListener("submit", (event) => {
    event.preventDefault();
    const form = event.target as HTMLFormElement;
    const body = JSON.stringify({
      title: field(form, "title"),
      genreId: Number(field(form, "genreId")),
      authorId: Number(field(form, "authorId")),
      quantity: Number(field(form, "quantity")),
    });
    const message = editingBookId ? "Книга обновлена." : "Книга создана.";
    void act(async () => {
      if (editingBookId) {
        await api(`/api/books/${editingBookId}`, { method: "PUT", body });
      } else {
        await api("/api/books", { method: "POST", body });
      }
      bookFormOpen = false;
      editingBookId = 0;
    }, message);
  });
}

async function viewMyRequests(): Promise<void> {
  const list = await api<BookRequest[]>("/api/requests/mine");
  $("main").innerHTML = `
    <h2>Мои запросы</h2>
    ${list.length
      ? `
      <table>
        <thead><tr><th>№</th><th>Книга</th><th>Кол-во</th><th>Статус</th><th>Создан</th><th></th></tr></thead>
        <tbody>${list
        .map(
          (r) => `<tr>
            <td>${r.id}</td>
            <td>${esc(r.bookTitle)}</td>
            <td>${r.quantity}</td>
            <td><span class="status s${r.status}">${STATUS_LABELS[r.status]}</span></td>
            <td>${fmtDate(r.createdAt)}</td>
            <td>${r.status === 0
              ? `<button class="btn btn-small btn-danger" data-cancel="${r.id}">Отменить</button>`
              : ""
            }</td>
          </tr>`,
        )
        .join("")}</tbody>
      </table>`
      : `<div class="card empty">Вы ещё не оставляли запросов.</div>`
    }`;

  document.querySelectorAll<HTMLButtonElement>("[data-cancel]").forEach((btn) =>
    btn.addEventListener("click", () => {
      void act(async () => {
        await api(`/api/requests/${btn.dataset.cancel}/cancel`, {
          method: "POST",
        });
      }, "Запрос отменён.");
    }),
  );
}

async function viewMyLoans(): Promise<void> {
  const list = await api<BookLoan[]>("/api/loans/mine");
  $("main").innerHTML = `
    <h2>Мои книги на руках</h2>
    ${list.length ? loansTable(list, false) : `<div class="card empty">Сейчас у вас нет книг на руках.</div>`}`;
}

async function viewClients(): Promise<void> {
  if (loansClientId > 0) {
    const [client, loans] = await Promise.all([
      api<Client>(`/api/clients/${loansClientId}`),
      api<BookLoan[]>(`/api/loans?clientId=${loansClientId}`),
    ]);
    $("main").innerHTML = `
      <h2>Книги клиента: ${esc(client.firstName + " " + client.lastName)}</h2>
      <p class="hint">${esc(client.email)} · ${esc(client.phoneNumber)}</p>
      <p><button class="btn btn-ghost" id="clients-back" type="button">← К списку клиентов</button></p>
      ${loans.length ? loansTable(loans, false) : `<div class="card empty">Книг на руках нет.</div>`}`;
    $("clients-back").addEventListener("click", () => {
      loansClientId = 0;
      void showTab();
    });
    return;
  }

  const clients = await api<Client[]>("/api/clients");
  $("main").innerHTML = `
    <h2>Клиенты</h2>
    ${clients.length
      ? `
      <table>
        <thead><tr><th>Имя</th><th>Телефон</th><th>Email</th><th></th></tr></thead>
        <tbody>${clients
        .map(
          (c) => `<tr>
            <td>${esc(c.firstName + " " + c.lastName)}</td>
            <td>${esc(c.phoneNumber)}</td>
            <td>${esc(c.email)}</td>
            <td><button class="btn btn-small" data-loans="${c.id}">Книги на руках</button></td>
          </tr>`,
        )
        .join("")}</tbody>
      </table>`
      : `<div class="card empty">Клиентов нет.</div>`
    }`;

  document.querySelectorAll<HTMLButtonElement>("[data-loans]").forEach((btn) =>
    btn.addEventListener("click", () => {
      loansClientId = Number(btn.dataset.loans);
      void showTab();
    }),
  );
}

async function viewEmployees(): Promise<void> {
  const list = await api<Employee[]>("/api/admins");
  $("main").innerHTML = `
    <h2>Сотрудники</h2>
    <form class="card" id="employee-form">
      <h3>Новый сотрудник</h3>
      <div class="filters">
        <label>Имя <input name="firstName" required></label>
        <label>Фамилия <input name="lastName" required></label>
        <label>Телефон <input name="phoneNumber" required></label>
        <label>Email <input name="email" type="email" required></label>
        <label>Пароль <input name="password" type="text" required></label>
        <label>ИНН <input name="inn" required></label>
        <button class="btn" type="submit">Добавить</button>
      </div>
      <p class="hint">Новый сотрудник получит роль «Сотрудник» и сможет войти сразу после создания.</p>
    </form>
    ${list.length
      ? `
      <table>
        <thead><tr><th>Имя</th><th>Телефон</th><th>Email</th><th>ИНН</th><th>Роль</th><th></th></tr></thead>
        <tbody>${list
        .map(
          (e) => `<tr>
            <td>${esc(e.lastName + " " + e.firstName)}</td>
            <td>${esc(e.phoneNumber)}</td>
            <td>${esc(e.email)}</td>
            <td>${esc(e.inn)}</td>
            <td><span class="status ${e.role === "Admin" ? "s1" : "s3"}">${e.role === "Admin" ? "Админ" : "Сотрудник"}</span></td>
            <td>${e.id === me!.id
              ? `<span class="hint">Это вы</span>`
              : `<button class="btn btn-small btn-danger" data-del-empl="${e.id}">Удалить</button>`
            }</td>
          </tr>`,
        )
        .join("")}</tbody>
      </table>`
      : `<div class="card empty">Сотрудников нет.</div>`
    }`;

  $("employee-form").addEventListener("submit", (event) => {
    event.preventDefault();
    const form = event.target as HTMLFormElement;
    const body = JSON.stringify({
      firstName: field(form, "firstName"),
      lastName: field(form, "lastName"),
      phoneNumber: field(form, "phoneNumber"),
      email: field(form, "email"),
      password: field(form, "password"),
      inn: field(form, "inn"),
    });
    void act(async () => {
      await api("/api/admins", { method: "POST", body });
      form.reset();
    }, "Сотрудник добавлен.");
  });

  document.querySelectorAll<HTMLButtonElement>("[data-del-empl]").forEach((btn) =>
    btn.addEventListener("click", () => {
      const employee = list.find((e) => e.id === Number(btn.dataset.delEmpl))!;
      if (!window.confirm(`Удалить сотрудника «${employee.lastName} ${employee.firstName}»? Все записи о выданных им книгах будут удалены.`))
        return;
      const body = JSON.stringify({ id: employee.id });
      void act(async () => {
        await api("/api/admins", { method: "DELETE", body });
      }, "Сотрудник удалён.");
    }),
  );
}

function statusOptions(): string {
  return `${opt("", "Все", requestStatusFilter === "")}
    ${opt("Pending", "Ожидает", requestStatusFilter === "Pending")}
    ${opt("Approved", "Одобрен", requestStatusFilter === "Approved")}
    ${opt("Rejected", "Отклонён", requestStatusFilter === "Rejected")}
    ${opt("Cancelled", "Отменён", requestStatusFilter === "Cancelled")}`;
}

async function viewRequests(): Promise<void> {
  const qs = requestStatusFilter ? `?status=${requestStatusFilter}` : "";
  const list = await api<BookRequest[]>(`/api/requests${qs}`);
  $("main").innerHTML = `
    <h2>Запросы на взятие книг</h2>
    <form class="filters" id="req-filter">
      <label>Статус <select name="status">${statusOptions()}</select></label>
      <button class="btn" type="submit">Показать</button>
    </form>
    ${list.length
      ? `
      <table>
        <thead><tr><th>№</th><th>Клиент</th><th>Книга</th><th>Кол-во</th><th>Статус</th><th>Создан</th><th></th></tr></thead>
        <tbody>${list
        .map(
          (r) => `<tr>
            <td>${r.id}</td>
            <td>${esc(r.clientName)}</td>
            <td>${esc(r.bookTitle)}</td>
            <td>${r.quantity}</td>
            <td><span class="status s${r.status}">${STATUS_LABELS[r.status]}</span></td>
            <td>${fmtDate(r.createdAt)}</td>
            <td>${r.status === 0
              ? `<div class="row-actions">
                <button class="btn btn-small" data-approve="${r.id}">Одобрить</button>
                <button class="btn btn-small btn-danger" data-reject="${r.id}">Отклонить</button>
              </div>`
              : ""
            }</td>
          </tr>`,
        )
        .join("")}</tbody>
      </table>`
      : `<div class="card empty">Запросов нет.</div>`
    }`;

  $("req-filter").addEventListener("submit", (event) => {
    event.preventDefault();
    requestStatusFilter = field(event.target as HTMLFormElement, "status");
    void showTab();
  });

  document
    .querySelectorAll<HTMLButtonElement>("[data-approve]")
    .forEach((btn) =>
      btn.addEventListener("click", () => {
        void act(async () => {
          await api(`/api/requests/${btn.dataset.approve}/approve`, {
            method: "POST",
          });
        }, "Запрос одобрен, книги выданы.");
      }),
    );

  document.querySelectorAll<HTMLButtonElement>("[data-reject]").forEach((btn) =>
    btn.addEventListener("click", () => {
      void act(async () => {
        await api(`/api/requests/${btn.dataset.reject}/reject`, {
          method: "POST",
        });
      }, "Запрос отклонён.");
    }),
  );
}

async function viewActiveLoans(): Promise<void> {
  const list = await api<BookLoan[]>("/api/loans/active");
  $("main").innerHTML = `
    <h2>Книги на руках</h2>
    ${list.length ? loansTable(list, true) : `<div class="card empty">Все книги сданы.</div>`}`;

  document.querySelectorAll<HTMLButtonElement>("[data-return]").forEach((btn) =>
    btn.addEventListener("click", () => {
      void act(async () => {
        await api(`/api/loans/${btn.dataset.return}/return`, {
          method: "POST",
        });
      }, "Возврат подтверждён, количество обновлено.");
    }),
  );
}

function loansTable(list: BookLoan[], withReturn: boolean): string {
  return `
    <table>
      <thead><tr><th>Книга</th><th>Клиент</th><th>Кол-во</th><th>Выдана</th><th>Сотрудник</th><th></th></tr></thead>
      <tbody>${list
      .map(
        (l) => `<tr>
          <td>${esc(l.bookTitle)}</td>
          <td>${esc(l.clientName)}</td>
          <td>${l.quantity}</td>
          <td>${fmtDate(l.issuedAt)}</td>
          <td>${esc(l.employeeName)}</td>
          <td>${withReturn
            ? `<button class="btn btn-small" data-return="${l.id}">Подтвердить возврат</button>`
            : ""
          }</td>
        </tr>`,
      )
      .join("")}</tbody>
    </table>`;
}

void start();
