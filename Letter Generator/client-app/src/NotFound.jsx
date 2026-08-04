import { Link } from 'react-router-dom';
import { ROUTES } from './routes';

export default function NotFound() {
  return (
    <main className="min-h-screen bg-slate-50 text-slate-900">
      <div className="mx-auto flex min-h-screen max-w-4xl flex-col items-center justify-center gap-6 px-6 py-16 text-center">
        <p className="text-sm font-semibold uppercase tracking-[0.24em] text-slate-500">Page not found</p>
        <h1 className="text-4xl font-semibold text-slate-900">404 — We couldn't find that page.</h1>
        <p className="max-w-2xl text-base text-slate-600">
          The link you followed may be broken, or the page may have been moved. Use the button below to return to the safe homepage.
        </p>
        <Link
          to={ROUTES.home}
          className="inline-flex items-center justify-center rounded-full bg-slate-900 px-6 py-3 text-sm font-semibold text-white transition hover:bg-slate-800 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-slate-900"
          aria-label="Return to home page"
        >
          Return home
        </Link>
      </div>
    </main>
  );
}
