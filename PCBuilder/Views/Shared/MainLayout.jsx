
import Header from './Header'
import Footer from './Footer'

function MainLayout({ children }) {
  return (
    <div className="app">
      <Header />
      <main className="main-content">
        {children}
      </main>
      <Footer />
    </div>
  )
}

export default MainLayout
