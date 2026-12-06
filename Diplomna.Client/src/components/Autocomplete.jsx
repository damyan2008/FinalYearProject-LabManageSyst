import { useId, useState } from 'react';

/**
 * Text input with a suggestion list underneath (same look and keys as the invite box):
 * Arrow keys + Enter pick a suggestion, Escape closes the list.
 * `suggestions` is an array of strings, already filtered by the caller.
 */
export default function Autocomplete({ id, label, value, onChange, suggestions, placeholder, emptyText }) {
  const [isOpen, setIsOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);
  const listId = useId();

  const showList = isOpen && value.trim().length > 0;
  // Keep the highlighted row valid when the list gets shorter.
  const active = activeIndex < suggestions.length ? activeIndex : -1;

  function choose(suggestion) {
    onChange(suggestion);
    setIsOpen(false);
  }

  function handleKeyDown(event) {
    if (event.key === 'Escape') {
      setIsOpen(false);
      return;
    }
    if (!showList || suggestions.length === 0) {
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      setActiveIndex((active + 1) % suggestions.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      setActiveIndex((active - 1 + suggestions.length) % suggestions.length);
    } else if (event.key === 'Enter' && active >= 0) {
      event.preventDefault();
      choose(suggestions[active]);
    }
  }

  return (
    <div className="form-field suggest">
      {label && <label htmlFor={id}>{label}</label>}
      <input
        id={id}
        type="search"
        value={value}
        placeholder={placeholder}
        autoComplete="off"
        role="combobox"
        aria-label={label ? undefined : placeholder}
        aria-expanded={showList}
        aria-controls={listId}
        aria-autocomplete="list"
        aria-activedescendant={showList && active >= 0 ? `${listId}-${active}` : undefined}
        onChange={(event) => {
          onChange(event.target.value);
          setIsOpen(true);
          setActiveIndex(-1);
        }}
        onFocus={() => setIsOpen(true)}
        onBlur={() => setIsOpen(false)}
        onKeyDown={handleKeyDown}
      />

      {showList && (
        <ul className="suggest-list" id={listId} role="listbox">
          {suggestions.map((suggestion, index) => (
            <li
              key={suggestion}
              id={`${listId}-${index}`}
              role="option"
              aria-selected={index === active}
              className={index === active ? 'active' : undefined}
              // mousedown (not click) so it fires before the input loses focus.
              onMouseDown={(event) => {
                event.preventDefault();
                choose(suggestion);
              }}
              onMouseEnter={() => setActiveIndex(index)}
            >
              <span className="suggest-text">{suggestion}</span>
            </li>
          ))}
          {suggestions.length === 0 && <li className="suggest-empty">{emptyText ?? 'No matches.'}</li>}
        </ul>
      )}
    </div>
  );
}
