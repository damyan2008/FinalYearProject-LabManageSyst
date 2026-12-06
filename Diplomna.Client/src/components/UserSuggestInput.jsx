import { useEffect, useId, useRef, useState } from 'react';

import { labsApi } from '../api/labsApi.js';
import Avatar from './Avatar.jsx';

const DEBOUNCE_MS = 200;

/**
 * Username input with a suggestion list underneath. Suggestions come from the API and only
 * include users who can still be invited to this lab. Arrow keys + Enter pick one, Escape closes.
 */
export default function UserSuggestInput({ labId, value, onChange, errors, disabled }) {
  const [suggestions, setSuggestions] = useState([]);
  const [isOpen, setIsOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);
  const [isSearching, setIsSearching] = useState(false);
  const latestRequest = useRef(0);
  const listId = useId();
  const hasErrors = errors && errors.length > 0;

  useEffect(() => {
    const query = value.trim();

    if (!query) {
      setSuggestions([]);
      setIsSearching(false);
      return undefined;
    }

    setIsSearching(true);
    const requestNumber = ++latestRequest.current;

    const timer = setTimeout(async () => {
      try {
        const results = await labsApi.searchInvitable(labId, query);
        // Ignore answers to older keystrokes that arrive late.
        if (requestNumber === latestRequest.current) {
          setSuggestions(results);
          setActiveIndex(results.length > 0 ? 0 : -1);
        }
      } catch {
        if (requestNumber === latestRequest.current) {
          setSuggestions([]);
        }
      } finally {
        if (requestNumber === latestRequest.current) {
          setIsSearching(false);
        }
      }
    }, DEBOUNCE_MS);

    return () => clearTimeout(timer);
  }, [labId, value]);

  function choose(suggestion) {
    onChange(suggestion.userName);
    setIsOpen(false);
  }

  function handleKeyDown(event) {
    if (!isOpen || suggestions.length === 0) {
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      setActiveIndex((index) => (index + 1) % suggestions.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      setActiveIndex((index) => (index - 1 + suggestions.length) % suggestions.length);
    } else if (event.key === 'Enter' && activeIndex >= 0) {
      // Pick the suggestion instead of submitting the form.
      event.preventDefault();
      choose(suggestions[activeIndex]);
    } else if (event.key === 'Escape') {
      setIsOpen(false);
    }
  }

  const showList = isOpen && value.trim().length > 0;

  return (
    <div className="form-field suggest">
      <label htmlFor="invite-username">Username</label>
      <input
        id="invite-username"
        type="text"
        value={value}
        placeholder="Start typing a username..."
        autoComplete="off"
        disabled={disabled}
        role="combobox"
        aria-expanded={showList}
        aria-controls={listId}
        aria-autocomplete="list"
        aria-activedescendant={showList && activeIndex >= 0 ? `${listId}-${activeIndex}` : undefined}
        aria-invalid={hasErrors || undefined}
        onChange={(event) => {
          onChange(event.target.value);
          setIsOpen(true);
        }}
        onFocus={() => setIsOpen(true)}
        onBlur={() => setIsOpen(false)}
        onKeyDown={handleKeyDown}
      />

      {showList && (
        <ul className="suggest-list" id={listId} role="listbox">
          {suggestions.map((suggestion, index) => (
            <li
              key={suggestion.id}
              id={`${listId}-${index}`}
              role="option"
              aria-selected={index === activeIndex}
              className={index === activeIndex ? 'active' : undefined}
              // mousedown (not click) so it fires before the input loses focus.
              onMouseDown={(event) => {
                event.preventDefault();
                choose(suggestion);
              }}
              onMouseEnter={() => setActiveIndex(index)}
            >
              <Avatar name={suggestion.displayName} size="sm" />
              <span className="suggest-text">
                <strong>{suggestion.userName}</strong>
                {suggestion.displayName !== suggestion.userName && (
                  <span className="muted"> {suggestion.displayName}</span>
                )}
              </span>
            </li>
          ))}

          {!isSearching && suggestions.length === 0 && (
            <li className="suggest-empty">No users found that can be invited.</li>
          )}
          {isSearching && suggestions.length === 0 && <li className="suggest-empty">Searching...</li>}
        </ul>
      )}

      {hasErrors &&
        errors.map((message) => (
          <span key={message} className="field-error">
            {message}
          </span>
        ))}
    </div>
  );
}
