import { useNavigate } from 'react-router-dom'
import { useEffect, useRef, useState } from 'react'
import { request } from "./fetch"
import MultiSelectDropdown from "./StandardDropdown"
import "./ComponentEdit.css"

async function create_connector(name, standards) {
    const newConn = { id: 0, name: name, standards: standards }
    return request("/api/connector/new", 'POST', JSON.stringify(newConn))
}

async function attachConnToPart(partId, connTypeId, count) {
    const newConnLink = { id: connTypeId, count: count }
    return request(`/api/component/${partId}/connector/add`, 'POST', JSON.stringify(newConnLink))
}

async function submitPart(p) {
    const newPart = {
        Name: p.name,
        Description: p.description,
        Manufacturer: p.manufacturer,
        Model: p.model,
        Weight: Number(p.weight),
        Width: Number(p.width),
        Length: Number(p.length),
        Depth: Number(p.depth),
        Stock: Number(p.stock),
        Category: p.category,
        Price: Number(p.price)
    }
    return request(`/api/component/new`, 'POST', JSON.stringify(newPart))
}

function ComponentCreatorPage() {
    const navigate = useNavigate()

    const category_arr = [
        "Procesorius",
        "Motininė plokštė",
        "Operatyvioji atmintis",
        "Vaizdo plokštė",
        "Maitinimo blokas",
        "Procesoriaus aušintuvas"
    ];

    const [standard_list, setStandardList] = useState(null)
    const [loadError, setLoadError] = useState(null)
    const [connStandards, setConnStandards] = useState([])
    const [name, setName] = useState("")
    const [description, setDescription] = useState("")
    const [manufacturer, setManufacturer] = useState("")
    const [model, setModel] = useState("")
    const [weight, setWeight] = useState("")
    const [width, setWidth] = useState("")
    const [length, setLength] = useState("")
    const [depth, setDepth] = useState("")
    const [stock, setStock] = useState("")
    const [category, setCategory] = useState("")
    const [price, setPrice] = useState("")
    const [connectors, setConnectors] = useState([])
    const [connText, setConnText] = useState("")
    const [connCount, setConnCount] = useState(1)
    const [leaving, setLeaving] = useState(new Set())
    const [saving, setSaving] = useState(false)
    const connLocalId = useRef(0)

    useEffect(() => {
        let cancelled = false
        request('/api/standards', 'GET', null)
            .then(data => { if (!cancelled) setStandardList(data) })
            .catch(err => { if (!cancelled) setLoadError(err) })
        return () => { cancelled = true }
    }, [])

    if (loadError) return <p>Klaida: {loadError.message}</p>
    if (!standard_list) return <p>Kraunama…</p>

    const addConn = () => {
        const t = connText.trim()
        if (!t) return
        const count = Math.max(1, Number(connCount) || 1)
        setConnectors((prev) => [
            ...prev,
            { id: connLocalId.current++, text: t, standards: connStandards.slice(), count }
        ])
        setConnText("")
        setConnCount(1)
        setConnStandards([])
    }

    const removeConn = (id) => {
        setLeaving((prev) => new Set(prev).add(id))
        setTimeout(() => {
            setConnectors((prev) => prev.filter((i) => i.id !== id))
            setLeaving((prev) => {
                const next = new Set(prev)
                next.delete(id)
                return next
            })
        }, 190)
    }

    async function HandleSave() {
        if (saving) return
        setSaving(true)
        try {
            const part = await submitPart({
                name, description, manufacturer, model, weight,
                width, length, depth, stock, category, price
            })

            for (const conn of connectors) {
                const created = await create_connector(conn.text, conn.standards)
                await attachConnToPart(part.partId, created.id, conn.count)
            }

            navigate('/components')
        } catch (err) {
            alert(err.message)
            setSaving(false)
        }
    }

    return (
        <section className="order-details-page component-edit">
            <div className="page-heading">
                <h1>Komponento kūrimas</h1>
            </div>

            <div className="orders-table-container">
                <div className="order-details-empty">
                    <table className="orders-table">
                        <tbody>
                            <tr>
                                <td>Pavadinimas</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="text" value={name} onChange={(e) => setName(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Gamintojas</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="text" value={manufacturer} onChange={(e) => setManufacturer(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Modelis</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="text" value={model} onChange={(e) => setModel(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Aprašymas</td>
                                <td>
                                    <div className="payment-field">
                                        <textarea value={description} onChange={(e) => setDescription(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Ilgis</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="number" value={length} onChange={(e) => setLength(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Plotis</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="number" value={width} onChange={(e) => setWidth(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Gylis</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="number" value={depth} onChange={(e) => setDepth(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Masė(kg)</td>
                                <td>
                                    <div className="payment-field">
                                        <input type="number" value={weight} onChange={(e) => setWeight(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Kaina</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input type="number" value={price} onChange={(e) => setPrice(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Kiekis</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input type="number" value={stock} onChange={(e) => setStock(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Kategorija</td>
                                <td>
                                    <div className="payment-field">
                                        <select
                                            id="category"
                                            name="category"
                                            required
                                            value={category}
                                            onChange={(e) => setCategory(e.target.value)}
                                        >
                                            <option value="" disabled>Pasirinkite kategoriją</option>
                                            {category_arr.map((item) => (
                                                <option key={item} value={item}>{item}</option>
                                            ))}
                                        </select>
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Jungtys</td>
                                <td>
                                    <div className="ce-conn-form">
                                        <div className="ce-conn-name">
                                            <input
                                                value={connText}
                                                onChange={(e) => setConnText(e.target.value)}
                                                placeholder="Įvesti pavadinimą"
                                                maxLength={128}
                                            />
                                        </div>
                                        <div className="ce-conn-count">
                                            <input
                                                type="number"
                                                min={1}
                                                value={connCount}
                                                onChange={(e) => setConnCount(e.target.value)}
                                                placeholder="Kiekis"
                                            />
                                        </div>
                                        <MultiSelectDropdown
                                            placeholder="Standartai"
                                            options={standard_list.std_list}
                                            value={connStandards}
                                            onChange={setConnStandards}
                                        />
                                        <button type="button" className="ce-btn" onClick={addConn}>Pridėti</button>
                                    </div>

                                    <ul className="ce-conn-list">
                                        {connectors.map((connector) => (
                                            <li
                                                key={connector.id}
                                                className={`ce-conn-item ${leaving.has(connector.id) ? "leaving" : ""}`}
                                            >
                                                <span>{connector.count}× {connector.text}</span>
                                                <button
                                                    type="button"
                                                    className="ce-btn danger"
                                                    onClick={() => removeConn(connector.id)}
                                                >
                                                    Panaikinti
                                                </button>
                                            </li>
                                        ))}
                                    </ul>
                                </td>
                            </tr>
                        </tbody>
                    </table>

                    <div style={{ marginTop: "45px", marginBottom: "20px" }}>
                        <button className="primary-button" onClick={HandleSave} disabled={saving}>
                            {saving ? "Saugoma…" : "Išsaugoti"}
                        </button>
                    </div>

                    <div className="order-cancel-actions">
                        <a href="/components" className="secondary-button">Komponentų sąrašas</a>
                        <a href="/" className="secondary-button">Į pagrindinį puslapį</a>
                    </div>
                </div>
            </div>
        </section>
    )
}

export default ComponentCreatorPage