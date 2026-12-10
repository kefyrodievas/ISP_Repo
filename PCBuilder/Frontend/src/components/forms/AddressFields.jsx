import FormField from './FormField'

// Address inputs for the Adresas table, used on registration and profile editing.
// Field names start with "address." so readAddress() in addressForm.js can collect them.
function AddressFields({ address }) {
  return (
    <>
      <FormField
        id="address.country"
        label="Šalis"
        autoComplete="country-name"
        defaultValue={address?.country ?? 'Lietuva'}
      />
      <FormField
        id="address.city"
        label="Miestas"
        autoComplete="address-level2"
        defaultValue={address?.city}
      />
      <FormField
        id="address.street"
        label="Gatvė"
        autoComplete="address-line1"
        defaultValue={address?.street}
      />
      <div className="form-row">
        <div>
          <FormField
            id="address.houseNumber"
            label="Namo nr."
            required={false}
            defaultValue={address?.houseNumber ?? ''}
          />
        </div>
        <div>
          <FormField
            id="address.apartmentNumber"
            label="Buto nr."
            required={false}
            defaultValue={address?.apartmentNumber ?? ''}
          />
        </div>
      </div>
      <FormField
        id="address.postalCode"
        label="Pašto kodas"
        autoComplete="postal-code"
        placeholder="LT-00000"
        defaultValue={address?.postalCode}
      />
    </>
  )
}

export default AddressFields
