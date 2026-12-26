(() => {
    const form = document.querySelector('.self-form form');
    const list = form.querySelector('[data-terms]');
    const template = document.getElementById('term-template');
    const add = form.querySelector('[data-add]');
    const remove = form.querySelector('[data-remove]');
    function refresh() {
        Array.from(list.children).forEach((row, i) => row.querySelector('.term-number').textContent = i + 1);
        remove.disabled = list.children.length <= 1;
        add.disabled = list.children.length >= 32;
    }
    function append() {
        const row = template.content.cloneNode(true);
        row.querySelectorAll('input').forEach(input => {
            input.name = input.name.replace('INDEX', list.children.length);
            input.id = input.id.replace('INDEX', list.children.length);
            input.value = '';
        });
        list.append(row);
        refresh();
    }
    add.addEventListener('click', () => { append(); list.lastElementChild.querySelector('input').focus(); });
    remove.addEventListener('click', () => { if (list.children.length > 1) list.lastElementChild.remove(); refresh(); });
    form.querySelector('[data-sample]').addEventListener('click', () => {
        list.replaceChildren();
        const sample = [['2,82','2,82','18','0'], ['2,56','2,69','20','2'], ['2,31','2,56','19','3']];
        sample.forEach(values => {
            append();
            list.lastElementChild.querySelectorAll('input').forEach((el, i) => el.value = values[i]);
        });
        const fields = {AdmissionMethod:'Xét học bạ', AdmissionScore:'25,5', Debt:5, Planned:17, LowCourses:3, MediumCourses:1, HighCourses:1};
        Object.entries(fields).forEach(([name,v]) => form.elements.namedItem('Input.' + name).value = v);
        form.requestSubmit();
    });
    if (!list.children.length) append(); else refresh();
})();
