import { BrowserRouter, Routes, Route } from 'react-router-dom'
import { AuthProvider } from '../../../Views/Shared/AuthContext.jsx'
import { ProtectedPage } from '../../../Views/Shared/RequireAuth'
import MainLayout from '../../../Views/Shared/MainLayout'
import HomePage from '../../../Views/Home/HomePage'
import LoginPage from '../../../Views/Authentication/LoginPage'
import RegisterPage from '../../../Views/Authentication/RegisterPage'
import OrderListPage from '../../../Views/Orders/OrderListPage'
import OrderDetailsPage from '../../../Views/Orders/OrderViewPage'
import PaymentPage from '../../../Views/Orders/PaymentPage'
import PaymentResultPage from '../../../Views/Orders/PaymentResultPage'
import OrderCancelPage from '../../../Views/Orders/OrderCancelPage'
import CartPage from '../../../Views/Orders/CartPage'
import ComponentCatalogPage from '../../../Views/Search/ComponentCatalogPage'
import ComponentDetailsPage from '../../../Views/Search/ComponentDetailsPage'
import ReviewsPage from '../../../Views/Responses/ReviewsPage'
import ReviewCreationPage from '../../../Views/Responses/ReviewCreationPage'
import ReviewEditPage from '../../../Views/Responses/ReviewEditPage'
import DeletionConfirmationPage from '../../../Views/Responses/DeletionConfirmationPage'
import PriceHistoryPage from '../../../Views/Search/PriceHistoryPage'
import AccountListPage from '../../../Views/Administration/AccountListPage'
import ReviewAdministrationPage from '../../../Views/Administration/ReviewAdministrationPage'
import ConfigurationListPage from '../../../Views/Configuration/ConfigurationListPage'
import ConfigurationBuilderPage from '../../../Views/Configuration/ConfigurationBuilderPage'
import ComponentCreatorPage from '../../../Views/Seller/ComponentCreatorPage'
import ComponentEditPage from '../../../Views/Seller/ComponentEditPage'
import ComponentListPage from '../../../Views/Seller/ComponentListPage'
import DiscountPage from '../../../Views/Seller/DiscountPage'
import SalesReportPage from '../../../Views/Seller/SalesReportPage'
import ProfilePage from '../../../Views/Authentication/ProfileViewPage'
import ProfileEditPage from '../../../Views/Authentication/ProfileEditPage'
import ComponentDiscountPage from '../../../Views/Seller/ComponentDiscountPage'



import '../../../Views/Shared/global.css'
import '../../../Views/Shared/header.css'
import '../../../Views/Shared/footer.css'
import '../../../Views/Authentication/forms.css'
import '../../../Views/Home/home.css'
import '../../../Views/Orders/orders.css'
import '../../../Views/Search/catalog.css'
import '../../../Views/Orders/cart.css'
import '../../../Views/Administration/admin.css'
import '../../../Views/Seller/popup.css'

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
              <ReviewCreationPage />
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
              <DeletionConfirmationPage />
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
              <AccountListPage />
            </ProtectedLayoutPage>
          }
        />

        <Route
          path="/admin/reviews"
          element={
            <ProtectedLayoutPage role="Administratorius">
              <ReviewAdministrationPage />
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
          path="/components/new"
          element={
            <ProtectedLayoutPage role="Pardavėjas">
            <ComponentCreatorPage />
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
        <Route
          path="/components/:id/discounts"
          element={
            <ProtectedLayoutPage role="Pardavėjas">
            <ComponentDiscountPage />
            </ProtectedLayoutPage>
          }
        />
      </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}

export default App
