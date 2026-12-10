import { BrowserRouter, Routes, Route } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext.jsx'
import { ProtectedPage } from './auth/RequireAuth'
import MainLayout from './layouts/MainLayout'
import HomePage from './pages/home/HomePage'
import LoginPage from './pages/auth/LoginPage'
import RegisterPage from './pages/auth/RegisterPage'
import OrderListPage from './pages/orders/OrderListPage'
import OrderDetailsPage from './pages/orders/OrderDetailsPage'
import PaymentPage from './pages/orders/PaymentPage'
import PaymentResultPage from './pages/orders/PaymentResultPage'
import OrderCancelPage from './pages/orders/OrderCancelPage'
import CartPage from './pages/cart/CartPage'
import ComponentCatalogPage from './pages/catalog/ComponentCatalogPage'
import ComponentDetailsPage from './pages/catalog/ComponentDetailsPage'
import { ReviewsPage, ReviewCreatePage, ReviewEditPage, ReviewDeletePage } from './pages/catalog/ReviewsPages'
import PriceHistoryPage from './pages/catalog/PriceHistoryPage'
import AccountStatusPage from './pages/admin/AccountStatusPage'
import HideReviewPage from './pages/admin/HideReviewPage'
import ConfigurationListPage from './pages/configurations/ConfigurationListPage'
import ConfigurationBuilderPage from './pages/configurations/ConfigurationBuilderPage'
import ComponentBuilderPage from './pages/seller/ComponentCreatorPage'
import ComponentListPage from './pages/seller/ComponentListPage'
import DiscountPage from './pages/seller/DiscountPage'
import SalesReportPage from './pages/seller/SalesReportPage'
import ProfilePage from './pages/account/ProfilePage'
import ProfileEditPage from './pages/account/ProfileEditPage'



import './styles/global.css'
import './styles/header.css'
import './styles/footer.css'
import './styles/forms.css'
import './styles/home.css'
import './styles/orders.css'
import './styles/catalog.css'
import './styles/cart.css'
import './styles/admin.css'
import './styles/popup.css'

function ProtectedLayoutPage({ children, role }) {
  return (
    <MainLayout>
      <ProtectedPage role={role}>{children}</ProtectedPage>
    </MainLayout>
  )
}

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
      <Routes>
        <Route
          path="/"
          element={
            <MainLayout>
              <HomePage />
            </MainLayout>
          }
        />

        <Route
          path="/login"
          element={
            <MainLayout>
              <LoginPage />
            </MainLayout>
          }
        />

        <Route
          path="/register"
          element={
            <MainLayout>
              <RegisterPage />
            </MainLayout>
          }
        />

        <Route
          path="/orders"
          element={
            <ProtectedLayoutPage role="Pirkėjas">
              <OrderListPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/orders/:id"
          element={
            <ProtectedLayoutPage role="Pirkėjas">
              <OrderDetailsPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/orders/:id/payment"
          element={
            <ProtectedLayoutPage role="Pirkėjas">
              <PaymentPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/orders/:id/payment/result"
          element={
            <ProtectedLayoutPage role="Pirkėjas">
              <PaymentResultPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/orders/:id/cancel"
          element={
            <ProtectedLayoutPage role="Pirkėjas">
              <OrderCancelPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/cart"
          element={
            <ProtectedLayoutPage role="Pirkėjas">
              <CartPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/catalog"
          element={
            <MainLayout>
              <ComponentCatalogPage />
            </MainLayout>
          }
        />

        <Route
          path="/catalog/:id"
          element={
            <MainLayout>
              <ComponentDetailsPage />
            </MainLayout>
          }
        />

        <Route
          path="/catalog/:id/reviews"
          element={
            <MainLayout>
              <ReviewsPage />
            </MainLayout>
          }
        />

        <Route
          path="/catalog/:id/reviews/new"
          element={
            <MainLayout>
              <ReviewCreatePage />
            </MainLayout>
          }
        />

        <Route
          path="/catalog/:id/reviews/:reviewId/edit"
          element={
            <MainLayout>
              <ReviewEditPage />
            </MainLayout>
          }
        />

        <Route
          path="/catalog/:id/reviews/:reviewId/delete"
          element={
            <MainLayout>
              <ReviewDeletePage />
            </MainLayout>
          }
        />

        <Route
          path="/catalog/:id/price-history"
          element={
            <MainLayout>
              <PriceHistoryPage />
            </MainLayout>
          }
        />

        <Route
          path="/profile"
          element={
            <ProtectedLayoutPage>
              <ProfilePage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/profile/edit"
          element={
            <ProtectedLayoutPage>
              <ProfileEditPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/admin/accounts"
          element={
            <ProtectedLayoutPage role="Administratorius">
              <AccountStatusPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/admin/reviews"
          element={
            <ProtectedLayoutPage role="Administratorius">
              <HideReviewPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/configurations"
          element={
            <MainLayout>
              <ConfigurationListPage />
            </MainLayout>
          }
        />

        <Route
          path="/configurations/:id/build"
          element={
            <MainLayout>
              <ConfigurationBuilderPage />
            </MainLayout>
          }
        />
        <Route
          path="/components/:id"
          element={
            <ProtectedLayoutPage role="Pardavėjas">
              <ComponentBuilderPage />
            </ProtectedLayoutPage>
          }
        />
        <Route
          path="/components/:id/discount"
          element={
            <ProtectedLayoutPage role="Pardavėjas">
              <DiscountPage />
            </ProtectedLayoutPage>
          }
        />
        <Route
          path="/components"
          element={
            <ProtectedLayoutPage role="Pardavėjas">
              <ComponentListPage />
            </ProtectedLayoutPage>
          }
        />
        <Route
          path="/sales"
          element={
            <ProtectedLayoutPage role="Pardavėjas">
              <SalesReportPage />
            </ProtectedLayoutPage>
          }
        />
      </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}

export default App