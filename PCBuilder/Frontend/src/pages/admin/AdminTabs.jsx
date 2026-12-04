function AdminTabs({ active }) {
  return (
    <nav className="admin-tabs" aria-label="Administravimas">
      <a href="/admin/accounts" className={active === 'accounts' ? 'is-active' : ''}>
        Paskyros
      </a>
      <a href="/admin/reviews" className={active === 'reviews' ? 'is-active' : ''}>
        Atsiliepimai
      </a>
    </nav>
  )
}

export default AdminTabs
