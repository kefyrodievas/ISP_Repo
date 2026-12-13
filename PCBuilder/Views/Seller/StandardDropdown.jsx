import React, { useState, useEffect, useRef, useMemo } from "react";
import "./MultiSelectDropdown.css";

const MultiSelectDropdown = ({
  options = [],
  label,
  value = [],
  onChange,
  placeholder = "Pasirinkite",
}) => {
  const [isOpen, setIsOpen] = useState(false);
  const [searchText, setSearchText] = useState("");
  const dropdownRef = useRef(null);

  // Close on outside click or Escape
  useEffect(() => {
    const handleClickOutside = (e) => {
      if (dropdownRef.current && !dropdownRef.current.contains(e.target)) {
        setIsOpen(false);
      }
    };
    const handleKey = (e) => {
      if (e.key === "Escape") setIsOpen(false);
    };
    document.addEventListener("mousedown", handleClickOutside);
    document.addEventListener("keydown", handleKey);
    return () => {
      document.removeEventListener("mousedown", handleClickOutside);
      document.removeEventListener("keydown", handleKey);
    };
  }, []);

  // Clear the search box whenever the list closes
  useEffect(() => {
    if (!isOpen) setSearchText("");
  }, [isOpen]);

  const selectedSet = useMemo(() => new Set(value), [value]);

  const filteredOptions = useMemo(
    () =>
      options.filter((o) =>
        o.name.toLowerCase().includes(searchText.trim().toLowerCase())
      ),
    [options, searchText]
  );

  const allFilteredSelected =
    filteredOptions.length > 0 &&
    filteredOptions.every((o) => selectedSet.has(o.id));

  const toggleOption = (id) => {
    onChange(
      selectedSet.has(id) ? value.filter((v) => v !== id) : [...value, id]
    );
  };

  // Applies to the currently visible (filtered) options
  const toggleAll = () => {
    const ids = filteredOptions.map((o) => o.id);
    if (allFilteredSelected) {
      onChange(value.filter((v) => !ids.includes(v)));
    } else {
      onChange([...new Set([...value, ...ids])]);
    }
  };

  const clearAll = () => onChange([]);

  const selectedNames = options
    .filter((o) => selectedSet.has(o.id))
    .map((o) => o.name);

  return (
    <div ref={dropdownRef} className="msd">
      {label && <span className="msd-label">{label}</span>}

      <button
        type="button"
        className={`msd-header ${isOpen ? "open" : ""}`}
        onClick={() => setIsOpen((prev) => !prev)}
        aria-haspopup="listbox"
        aria-expanded={isOpen}
      >
        <span
          className={`msd-summary ${selectedNames.length ? "has-value" : ""}`}
        >
          {selectedNames.length ? selectedNames.join(", ") : placeholder}
        </span>
        {selectedNames.length > 0 && (
          <span className="msd-count">{selectedNames.length}</span>
        )}
        <span className="msd-chevron" aria-hidden="true" />
      </button>

      {isOpen && (
        <div className="msd-panel">
          <input
            type="text"
            className="msd-search"
            placeholder="Ieškoti..."
            value={searchText}
            onChange={(e) => setSearchText(e.target.value)}
            autoFocus
          />

          <label className="msd-option msd-select-all">
            <input
              type="checkbox"
              checked={allFilteredSelected}
              onChange={toggleAll}
              disabled={filteredOptions.length === 0}
            />
            <span>Pasirinkti visus</span>
          </label>

          <div className="msd-list" role="listbox" aria-multiselectable="true">
            {filteredOptions.length === 0 ? (
              <div className="msd-empty">Nieko nerasta</div>
            ) : (
              filteredOptions.map((option) => {
                const checked = selectedSet.has(option.id);
                return (
                  <label
                    key={option.id}
                    className={`msd-option ${checked ? "selected" : ""}`}
                  >
                    <input
                      type="checkbox"
                      checked={checked}
                      onChange={() => toggleOption(option.id)}
                    />
                    <span>{option.name}</span>
                  </label>
                );
              })
            )}
          </div>

          <div className="msd-footer">
            <button
              type="button"
              className="msd-link"
              onClick={clearAll}
              disabled={value.length === 0}
            >
              Išvalyti
            </button>
            <button
              type="button"
              className="msd-link primary"
              onClick={() => setIsOpen(false)}
            >
              Gerai
            </button>
          </div>
        </div>
      )}
    </div>
  );
};

export default MultiSelectDropdown;
//meow