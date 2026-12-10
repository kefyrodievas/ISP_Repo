// Collects the AddressFields inputs from a form's FormData.
export function readAddress(formData) {
  return {
    country: formData.get('address.country'),
    city: formData.get('address.city'),
    street: formData.get('address.street'),
    houseNumber: formData.get('address.houseNumber') || null,
    apartmentNumber: formData.get('address.apartmentNumber') || null,
    postalCode: formData.get('address.postalCode'),
  }
}
