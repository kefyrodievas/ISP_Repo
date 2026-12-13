import { useEffect, useRef, useState } from 'react'
import { request } from "./fetch"
import "./ComponentEdit.css"
 
const pad = (n) => String(n).padStart(2, "0")
// Local date, not toISOString(), which shifts the day for UTC+2/+3 users.
const toIso = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const dayOnly = (v) => (v ?? "").slice(0, 10)
const money = (v) =>
    Number(v ?? 0).toLocaleString("lt-LT", { style: "currency", currency: "EUR" })
 
function presetRange(key) {
    const today = new Date()
    if (key === "month") return [new Date(today.getFullYear(), today.getMonth(), 1), today]
    if (key === "year") return [new Date(today.getFullYear(), 0, 1), today]
    const from = new Date(today)
    from.setDate(from.getDate() - (key === "7" ? 6 : 29))
    return [from, today]
}
 
function validate(from, to) {
    if (!from || !to) return "Įveskite laikotarpio pradžią ir pabaigą"
    if (to < from) return "Pabaigos data negali būti ankstesnė už pradžios datą"
    const days = (new Date(to) - new Date(from)) / 86400000
    if (days > 366) return "Laikotarpis negali būti ilgesnis nei 366 dienos"
    return null
}
 
function SalesReportPage() {
    const [initialFrom, initialTo] = presetRange("30")
    const [from, setFrom] = useState(toIso(initialFrom))
    const [to, setTo] = useState(toIso(initialTo))
    const [report, setReport] = useState(null)
    const [error, setError] = useState(null)
    const [loading, setLoading] = useState(false)
    const latestRequest = useRef(0)
 
    const load = async (f = from, t = to) => {
        const problem = validate(f, t)
        if (problem) {
            setError(problem)
            return
        }
        const myId = ++latestRequest.current
        setLoading(true)
        setError(null)
        try {
            const data = await request(`/api/report/sales?from=${f}&to=${t}`, 'GET', null)
            if (myId === latestRequest.current) setReport(data)
        } catch (err) {
            if (myId === latestRequest.current) setError(err.message)
        } finally {
            if (myId === latestRequest.current) setLoading(false)
        }
    }
 
    // First load uses the default range (last 30 days).
    useEffect(() => { load() }, [])
 
    const applyPreset = (key) => {
        const [a, b] = presetRange(key)
        const f = toIso(a)
        const t = toIso(b)
        setFrom(f)
        setTo(t)
        load(f, t)
    }
 
    const maxDaily = report ? Math.max(0, ...report.daily.map((d) => d.revenue)) : 0
 
    return (
        <section className="order-details-page component-edit">
            <div className="page-heading">
                <h1>Pardavimų ataskaita</h1>
            </div>
 
            <div className="orders-table-container">
                <div className="order-details-empty">
                    <table className="orders-table">
                        <tbody>
                            <tr>
                                <td>Nuo</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input type="date" value={from} max={to} onChange={(e) => setFrom(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Iki</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input type="date" value={to} min={from} onChange={(e) => setTo(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Greitas pasirinkimas</td>
                                <td>
                                    <div className="ce-presets">
                                        <button type="button" className="ce-btn small" onClick={() => applyPreset("7")}>7 dienos</button>
                                        <button type="button" className="ce-btn small" onClick={() => applyPreset("30")}>30 dienų</button>
                                        <button type="button" className="ce-btn small" onClick={() => applyPreset("month")}>Šis mėnuo</button>
                                        <button type="button" className="ce-btn small" onClick={() => applyPreset("year")}>Šie metai</button>
                                    </div>
                                </td>
                            </tr>
                        </tbody>
                    </table>
 
                    <p style={{ marginTop: "8px", opacity: 0.7 }}>
                        Rodomi apmokėti užsakymai pagal apmokėjimo datą.
                    </p>
 
                    <div style={{ marginTop: "24px", marginBottom: "20px" }}>
                        <button className="primary-button" onClick={() => load()} disabled={loading}>
                            {loading ? "Kraunama…" : "Rodyti ataskaitą"}
                        </button>
                    </div>
 
                    {error && <p className="ce-error">{error}</p>}
 
                    {report && (
                        <>
                            <h2>
                                {dayOnly(report.from)} – {dayOnly(report.to)}
                            </h2>
 
                            {report.summary.orders === 0 ? (
                                <p>Per pasirinktą laikotarpį pardavimų nėra.</p>
                            ) : (
                                <>
                                    <table className="orders-table">
                                        <tbody>
                                            <tr><td>Užsakymai</td><td>{report.summary.orders}</td></tr>
                                            <tr><td>Parduota vienetų</td><td>{report.summary.units}</td></tr>
                                            <tr><td>Pajamos</td><td><strong>{money(report.summary.revenue)}</strong></td></tr>
                                            <tr><td>Vidutinis užsakymas</td><td>{money(report.summary.averageOrder)}</td></tr>
                                        </tbody>
                                    </table>
 
                                    {report.priceCheck && report.priceCheck.compared > 0 && (
                                        <p style={{ opacity: 0.7 }}>
                                            Kainų patikra: {report.priceCheck.matching} iš {report.priceCheck.compared} užsakymų
                                            sutampa su užsakymo suma.
                                        </p>
                                    )}
 
                                    <h3>Pagal kategorijas</h3>
                                    <table className="orders-table">
                                        <thead>
                                            <tr><th>Kategorija</th><th>Vienetai</th><th>Pajamos</th></tr>
                                        </thead>
                                        <tbody>
                                            {report.categories.map((c) => (
                                                <tr key={c.category}>
                                                    <td>{c.category}</td>
                                                    <td>{c.units}</td>
                                                    <td>{money(c.revenue)}</td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
 
                                    <h3>Perkamiausi komponentai</h3>
                                    <table className="orders-table">
                                        <thead>
                                            <tr><th>Komponentas</th><th>Kategorija</th><th>Vienetai</th><th>Vid. kaina</th><th>Pajamos</th></tr>
                                        </thead>
                                        <tbody>
                                            {report.parts.map((p) => (
                                                <tr key={p.partId}>
                                                    <td>{p.name}</td>
                                                    <td>{p.category}</td>
                                                    <td>{p.units}</td>
                                                    <td>{money(p.averagePrice)}</td>
                                                    <td>{money(p.revenue)}</td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
 
                                    <h3>Pagal dienas</h3>
                                    <div className="ce-scroll">
                                        <table className="orders-table">
                                            <thead>
                                                <tr><th>Data</th><th>Užsakymai</th><th>Vienetai</th><th>Pajamos</th><th></th></tr>
                                            </thead>
                                            <tbody>
                                                {report.daily.map((d) => (
                                                    <tr key={d.date}>
                                                        <td>{dayOnly(d.date)}</td>
                                                        <td>{d.orders}</td>
                                                        <td>{d.units}</td>
                                                        <td>{money(d.revenue)}</td>
                                                        <td className="ce-bar-cell">
                                                            <div className="ce-bar">
                                                                <span style={{ width: maxDaily ? `${(d.revenue / maxDaily) * 100}%` : 0 }} />
                                                            </div>
                                                        </td>
                                                    </tr>
                                                ))}
                                            </tbody>
                                        </table>
                                    </div>
                                </>
                            )}
                        </>
                    )}
 
                    <div className="order-cancel-actions" style={{ marginTop: "24px" }}>
                        <a href="/components" className="secondary-button">Komponentų sąrašas</a>
                        <a href="/" className="secondary-button">Į pagrindinį puslapį</a>
                    </div>
                </div>
            </div>
        </section>
    )
}
 
export default SalesReportPage
 