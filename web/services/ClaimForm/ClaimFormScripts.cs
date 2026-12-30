namespace web.Services.ClaimForm;

/// <summary>
/// The scripts the service runs inside the claim form's page. The form is a Vue app (Lime Forms): its store holds the fields and
/// exactly what the form would send, its date fields belong to a bootstrap date picker, and vee-validate checks the fields.
/// None of the scripts submits anything, clicks a button or presses a key (»Næste« and »Send« are pressed by ClaimFormService.Send.cs).
/// </summary>
internal static class ClaimFormScripts
{
    // Finds the form's Vue store, also inside a shadow root.
    private const string FindStore = """
        const findStore = () => {
          const seen = new Set();
          const visit = (node) => {
            if (!node || seen.has(node)) return null;
            seen.add(node);
            const vm = node.__vue__;
            if (vm && vm.$store && vm.$store.state && vm.$store.state.formData) return vm.$store.state;
            if (node.shadowRoot) for (const child of node.shadowRoot.querySelectorAll('*')) { const found = visit(child); if (found) return found; }
            return null;
          };
          for (const node of document.querySelectorAll('*')) { const found = visit(node); if (found) return found; }
          return null;
        };
        """;

    /// <summary>Every field in the form's store with its type and the values of its choices, as JSON, or null without a store.</summary>
    public const string ReadForm = "() => {" + FindStore + """
          const data = findStore()?.formData;
          if (!data) return null;
          return JSON.stringify(Object.values(data).map(f => ({
            uuid: f.part_uuid,
            type: f.type,
            options: (f.options || []).map(o => o !== null && typeof o === 'object' ? String(o.value) : String(o))
          })));
        }
        """;

    /// <summary>What the form would send (the fields with include_in_submission and has_input), in the form's order, as JSON.</summary>
    public const string ReadSubmission = "() => {" + FindStore + """
          const data = findStore()?.formData;
          if (!data) return null;
          return JSON.stringify(Object.values(data)
            .filter(f => f.include_in_submission === true && f.has_input === true)
            .sort((a, b) => (a.module_index - b.module_index) || (a.part_index - b.part_index))
            .map(f => {
              const value = f.value === null || f.value === undefined ? '' : String(f.value);
              const option = (f.options || []).find(o => o !== null && typeof o === 'object' && String(o.value) === value);
              return { uuid: f.part_uuid, label: f.label || '', value, text: option ? String(option.text) : null };
            }));
        }
        """;

    /// <summary>Where the form sends the claim, and its own id for this filling, as JSON, or null without a store.</summary>
    public const string ReadTarget = "() => {" + FindStore + """
          const form = findStore()?.form;
          return form ? JSON.stringify({ endpoint: form.endpoint || null, requestId: form.xLimeFormsRequestId || null }) : null;
        }
        """;

    /// <summary>
    /// Sets a date field through its own date picker (the field's Vue component owns it as vm.dp). setDate fires the same change
    /// as a click on a day; a value written into the read-only input from outside never reaches the form's store.
    /// </summary>
    public const string SetDate = """
        ([uuid, value]) => {
          for (const node of document.querySelectorAll('*')) {
            const vm = node.__vue__;
            if (vm && vm.data && vm.data.uuid === uuid && vm.dp) {
              vm.dp.datepicker('setDate', value);
              vm.dp.datepicker('hide');
              return true;
            }
          }
          return false;
        }
        """;

    /// <summary>
    /// Runs the form's own validation without sending (the validator with the most fields is the form's), then returns the errors
    /// shown under the visible fields as JSON. Hidden fields (the G6 questions) are validated too, so only the shown errors count.
    /// </summary>
    public const string Validate = """
        async () => {
          const validators = new Set();
          for (const node of document.querySelectorAll('*')) {
            const vm = node.__vue__;
            if (vm && vm.$validator && vm.$validator.validateAll) validators.add(vm.$validator);
          }
          const best = [...validators].sort((a, b) => ((b.fields && b.fields.items || []).length) - ((a.fields && a.fields.items || []).length))[0];
          if (best) { try { await best.validateAll(); } catch (e) { } }
          await new Promise(resolve => setTimeout(resolve, 100));
          return JSON.stringify([...document.querySelectorAll('.form-group[data-vv-name]')]
            .filter(group => group.offsetParent !== null)
            .map(group => {
              const error = group.querySelector('.help-block');
              const message = error && error.style.display !== 'none' ? error.textContent.trim() : '';
              return { uuid: group.getAttribute('data-vv-name') || '', label: group.getAttribute('data-vv-as') || '', message };
            })
            .filter(x => x.message));
        }
        """;

    /// <summary>Tells the form a text field was left, as a user would (some of its checks run on blur).</summary>
    public const string Blur = "element => element.dispatchEvent(new Event('blur'))";

    /// <summary>
    /// Before the PDF, on a page as wide as the PDF's: a field and its label stay on one page, a text area grows to its whole text, and a
    /// text field whose value is wider than the field is shown as a box that wraps the whole value (the field is hidden), so nothing in
    /// the PDF is cut off. Only changes how the page looks; sends nothing.
    /// </summary>
    public const string FitForPdf = """
        () => {
          const style = document.createElement('style');
          style.textContent = '.form-field, .form-group { break-inside: avoid; page-break-inside: avoid; }';
          document.head.append(style);
          for (const area of document.querySelectorAll('textarea')) {
            area.style.overflow = 'hidden';
            area.style.height = 'auto';
            area.style.height = (area.scrollHeight + 2) + 'px';
          }
          for (const input of document.querySelectorAll('input')) {
            if (!['text', 'email', 'tel', 'number', 'search', 'url'].includes(input.type) || input.offsetParent === null) continue;
            if (input.scrollWidth <= input.clientWidth) continue;
            const look = getComputedStyle(input);
            const box = document.createElement('div');
            box.textContent = input.value;
            for (const name of ['font', 'color', 'padding', 'border', 'borderRadius', 'backgroundColor', 'lineHeight']) box.style[name] = look[name];
            box.style.boxSizing = 'border-box';
            box.style.width = '100%';
            box.style.whiteSpace = 'pre-wrap';
            box.style.overflowWrap = 'anywhere';
            box.style.minHeight = input.offsetHeight + 'px';
            input.style.display = 'none';
            input.after(box);
          }
          return true;
        }
        """;
}
