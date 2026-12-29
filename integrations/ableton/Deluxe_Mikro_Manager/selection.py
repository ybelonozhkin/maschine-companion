import math
import time

from .editing import all_notes, grid_step, target_clip


class NoteSelection:
    def __init__(self, song, visible, log=None):
        self.song, self.visible = song, visible
        self.log = log or (lambda message: None)
        self.enabled = False
        self.available = False
        self.clip = None
        self.track = None
        self.pitches = set()
        self.cursor = None
        self.anchor = None
        self._notes = []
        self._present = set()
        self._next_read = 0
        self.page = 0
        self._property_buffer = []
        self._note_buffer = []
        self.insertion_position = 0.0
        self._undo_open = False
        self._undo_target = None
        self._undo_deadline = 0

    @property
    def enabled(self):
        return self._enabled

    @enabled.setter
    def enabled(self, value):
        try:
            if not value:
                self.finish_edit()
        finally:
            self._enabled = value

    def finish_edit(self):
        if getattr(self, "_undo_open", False):
            self._undo_open = False
            self._undo_target = None
            self.song.end_undo_step()

    def sync(self, now=0):
        if self._undo_open and time.monotonic() >= self._undo_deadline:
            self.finish_edit()
        clip = target_clip(self.song) if self.visible() else None
        self.available = clip is not None
        if self.enabled and (clip is None or self.song.view.selected_track != self.track):
            self.enabled = False
        if clip != self.clip:
            self.finish_edit()
            self.clip = clip
            self.pitches.clear()
            self.cursor = self.anchor = None
            self.insertion_position = self.clip_bounds()[0] if clip is not None else 0.0
            self._next_read = 0
        if self._undo_open:
            ids = tuple(sorted(n.note_id for n in self.clip.get_selected_notes_extended()))
            if (self.clip, ids, self.page) != self._undo_target:
                self.finish_edit()
        if self.enabled and (now == 0 or now >= self._next_read):
            self._next_read = now + 0.2
            self._notes = list(all_notes(clip))
            self._present = {n.pitch for n in self._notes}
            self.pitches.intersection_update(self._present)
            ids = {n.note_id for n in self._notes}
            if self.cursor not in ids:
                self.cursor = self.anchor = None
        return self.available

    def toggle(self):
        if self.enabled:
            self.enabled = False
            return
        if not self.sync():
            return
        self.enabled = True
        self.page = 0
        self.track = self.song.view.selected_track
        self.pitches = {n.pitch for n in self.clip.get_selected_notes_extended()}
        self.cursor = self.anchor = None
        self.sync()

    def _select(self, notes):
        self.clip.deselect_all_notes()
        ids = tuple(n.note_id for n in notes)
        if ids:
            self.clip.select_notes_by_id(ids)

    def pad(self, pitch):
        self.finish_edit()
        self.sync()
        if not self.enabled or pitch not in self._present:
            return
        if pitch in self.pitches:
            self.pitches.remove(pitch)
        else:
            self.pitches.add(pitch)
        self.cursor = self.anchor = None
        self._select([n for n in self._notes if n.pitch in self.pitches])

    def turn(self, delta, extend=False):
        self.finish_edit()
        self.sync()
        if not self.enabled or not delta:
            return
        notes = sorted((n for n in self._notes if n.pitch in self.pitches),
                       key=lambda n: (n.start_time, n.pitch, n.note_id))
        if not notes:
            return
        ids = [n.note_id for n in notes]
        index = ids.index(self.cursor) if self.cursor in ids else None
        if extend:
            if self.anchor not in ids:
                self.anchor = self.cursor if index is not None else ids[0 if delta > 0 else -1]
            if index is None:
                index = ids.index(self.anchor)
            index = max(0, min(len(notes) - 1, index + delta))
            anchor = ids.index(self.anchor)
            chosen = notes[min(anchor, index):max(anchor, index) + 1]
        else:
            self.anchor = None
            index = (0 if delta > 0 else len(notes) - 1) if index is None else max(0, min(len(notes) - 1, index + delta))
            chosen = [notes[index]]
        self.cursor = ids[index]
        self._select(chosen)

    def erase(self):
        self.finish_edit()
        self.sync()
        if not self.enabled:
            return
        ids = tuple(n.note_id for n in self.clip.get_selected_notes_extended())
        if not ids:
            return
        self.song.begin_undo_step()
        try:
            self.clip.remove_notes_by_id(ids)
        finally:
            self.song.end_undo_step()
        self._next_read = 0
        self.sync()

    def can_erase(self):
        return self.enabled and bool(len(self.clip.get_selected_notes_extended()))

    def edited(self):
        self.finish_edit()
        self.sync()
        if self.enabled:
            self.pitches = {n.pitch for n in self.clip.get_selected_notes_extended()}

    def masks(self, pitches):
        present = self._present if self.enabled else ()
        available = sum(1 << i for i, n in enumerate(pitches) if n >= 0 and n in present)
        selected = sum(1 << i for i, n in enumerate(pitches) if n >= 0 and n in self.pitches)
        return available, selected

    # These fields belong to Live's existing notes; never recreate the notes.
    PROPERTIES = (("velocity", "VELOCITY", 1.0, 127.0, 1.0, 100.0),
                  ("probability", "CHANCE", 0.0, 1.0, 0.01, 1.0),
                  ("velocity_deviation", "VELOCITY RANGE", -127.0, 127.0, 1.0, 0.0),
                  ("duration", "LENGTH", 1.0 / 64, 16384.0, 1.0 / 16, 0.25),
                  ("mute", "NOTE ACTIVE", 0.0, 1.0, 1.0, 0.0))

    def navigate(self, delta):
        self.finish_edit()
        self.sync()
        if self.enabled:
            self.page = max(0, min(len(self.PROPERTIES), self.page + delta))

    def _property_notes(self, refresh=True):
        if not self.enabled or not self.page:
            return [], []
        if refresh:
            self.sync()
        if not self.enabled:
            return [], []
        notes = self.clip.get_selected_notes_extended()
        field = self.PROPERTIES[self.page - 1][0]
        try:
            values = [float(getattr(n, field)) for n in notes]
            if not all(math.isfinite(v) for v in values):
                return [], []
        except (AttributeError, TypeError, ValueError):
            return [], []
        return notes, values

    def property_state(self):
        if not self.page:
            return 0, 0, "EVENTS", "NOTE SELECT"
        notes, values = self._property_notes(False)
        title = self.PROPERTIES[self.page - 1][1]
        if not values:
            return self.page, 0, title, "NO NOTES" if not self.can_erase() else "UNAVAILABLE"
        if self.page == 5:
            text = "MIXED" if min(values) != max(values) else "OFF" if values[0] else "ON"
            return self.page, 1, title, text
        def display(v):
            return "{:g}".format(round(v * (100 if self.page == 2 else 1), 4 if self.page == 4 else 2))
        low, high = min(values), max(values)
        text = display(low) if math.isclose(low, high, abs_tol=1e-9) else display(low) + ".." + display(high)
        return self.page, 1, title, text + ("%" if self.page == 2 else " BEATS" if self.page == 4 else "")

    def property_turn(self, delta, fast=False):
        self._modify_property(delta * (5 if fast else 1), False)

    def encoder_press(self):
        self.sync()
        if not self.enabled:
            return
        if self.page:
            self.property_reset()
            return
        self.finish_edit()
        self.pitches = {note.pitch for note in self._notes}
        self.cursor = self.anchor = None
        self._select(self._notes)

    def property_reset(self):
        self._modify_property(0, True)

    def _modify_property(self, delta, reset):
        notes, values = self._property_notes()
        if not values:
            self.finish_edit()
            return
        field, _, low, high, step, default = self.PROPERTIES[self.page - 1]
        amount = max(low - min(values), min(high - max(values), delta * step))
        updated = [default if reset else max(low, min(high, v + amount)) for v in values]
        if field == "mute":
            updated = [False if reset or delta > 0 else True for _ in values]
        if all(math.isclose(a, b, abs_tol=1e-9) for a, b in zip(values, updated)):
            return
        target = (self.clip, tuple(sorted(n.note_id for n in notes)), self.page)
        if self._undo_open and target != self._undo_target:
            self.finish_edit()
        if not self._undo_open:
            self.song.begin_undo_step()
            self._undo_open, self._undo_target = True, target
        try:
            for note, value in zip(notes, updated):
                setattr(note, field, value)
            self.clip.apply_note_modifications(notes)
        except Exception:
            self.finish_edit()
            raise
        self._undo_deadline = time.monotonic() + 0.4
        self._next_read = 0

    PROPERTY_FIELDS = ("velocity", "probability", "velocity_deviation", "duration", "mute")

    def clip_bounds(self):
        clip = self.clip
        if getattr(clip, "looping", True):
            return float(getattr(clip, "loop_start", 0.0)), float(getattr(clip, "loop_end", 4.0))
        return float(clip.start_marker), float(clip.end_marker)

    def insertion_turn(self, delta, fast=False):
        self.finish_edit()
        self.sync()
        if not self.enabled or not delta:
            return
        step = grid_step(self.clip) or 0.25
        start, end = self.clip_bounds()
        position = self.insertion_position + delta * step * (4 if fast else 1)
        self.insertion_position = max(start, min(end, round(position / step) * step))

    def insertion_label(self):
        start, end = self.clip_bounds()
        self.insertion_position = max(start, min(end, self.insertion_position))
        beat = 4.0 / getattr(self.clip, "signature_denominator", 4)
        bar = beat * getattr(self.clip, "signature_numerator", 4)
        position = self.insertion_position
        return "{}.{:g}.{:g}".format(int(position // bar) + 1,
            int((position % bar) // beat) + 1, round((position % beat) / (beat / 4.0) + 1, 3))

    def can_copy_notes(self):
        return self.enabled and bool(len(self.clip.get_selected_notes_extended()))

    def can_paste_notes(self):
        if not self.enabled or not self._note_buffer:
            return False
        start, end = self.clip_bounds()
        span = max(n["start_time"] + n["duration"] for n in self._note_buffer)
        return start <= self.insertion_position and self.insertion_position + span <= end + 1e-9

    def copy_notes(self):
        self.finish_edit()
        self.sync()
        if not self.can_copy_notes():
            return False
        notes = sorted(self.clip.get_selected_notes_extended(), key=lambda n: (n.start_time, n.pitch, n.note_id))
        origin = min(n.start_time for n in notes)
        fields = ("pitch", "start_time") + self.PROPERTY_FIELDS + ("release_velocity",)
        buffer = [{field: getattr(n, field) for field in fields if hasattr(n, field)} for n in notes]
        for values in buffer:
            values["start_time"] -= origin
        self._note_buffer = buffer
        step = grid_step(self.clip) or 0.25
        self.insertion_position = min(self.clip_bounds()[1],
            math.ceil((max(n.start_time + n.duration for n in notes) - 1e-9) / step) * step)
        self.log("Deluxe Mikro Manager notes copied: count={}".format(len(buffer)))
        return True

    def paste_notes(self):
        self.finish_edit()
        self.sync()
        if not self.can_paste_notes():
            return False
        from Live.Clip import MidiNoteSpecification
        specifications = []
        for stored in self._note_buffer:
            values = dict(stored)
            values["start_time"] += self.insertion_position
            specifications.append(MidiNoteSpecification(**values))
        before = {n.note_id for n in all_notes(self.clip)}
        self.song.begin_undo_step()
        try:
            self.clip.add_new_notes(tuple(specifications))
            inserted = [n for n in all_notes(self.clip) if n.note_id not in before]
            self._select(inserted)
        finally:
            self.song.end_undo_step()
        self.pitches = {n.pitch for n in inserted}
        self.cursor = self.anchor = None
        self._next_read = 0
        self.log("Deluxe Mikro Manager notes pasted: count={}; position={:g}".format(
            len(inserted), self.insertion_position))
        return True

    def _clipboard_notes(self):
        if not self.enabled or not self.page:
            return []
        return sorted(self.clip.get_selected_notes_extended(),
                      key=lambda n: (n.start_time, n.pitch, n.note_id))

    def can_copy_properties(self):
        notes = self._clipboard_notes()
        return bool(notes) and all(all(hasattr(n, field) for field in self.PROPERTY_FIELDS) for n in notes)

    def can_paste_properties(self):
        return bool(self._property_buffer) and self.can_copy_properties()

    def copy_properties(self):
        self.finish_edit()
        self.sync()
        if not self.can_copy_properties():
            return False
        # Store plain values, never Live note objects or IDs from the source clip.
        self._property_buffer = [tuple(getattr(n, field) for field in self.PROPERTY_FIELDS)
                                 for n in self._clipboard_notes()]
        self.log("Deluxe Mikro Manager properties copied: count={}; values={}".format(
            len(self._property_buffer), self._property_buffer[:16]))
        return True

    def paste_properties(self):
        self.finish_edit()
        self.sync()
        if not self.can_paste_properties():
            return False
        # Keep the native vector returned by Live for apply_note_modifications.
        # Sorting is only for matching; unchanged target entries stay untouched.
        notes = self.clip.get_selected_notes_extended()
        ordered = sorted(notes, key=lambda n: (n.start_time, n.pitch, n.note_id))
        before = self._property_snapshot(ordered)
        changed = False
        for note, values in zip(ordered, self._property_buffer):
            if any(getattr(note, field) != value for field, value in zip(self.PROPERTY_FIELDS, values)):
                for field, value in zip(self.PROPERTY_FIELDS, values):
                    setattr(note, field, value)
                changed = True
        if not changed:
            self.log("Deluxe Mikro Manager properties paste: sources={}; targets={}; no changes; before={}".format(
                len(self._property_buffer), len(ordered), before))
            return False
        self.song.begin_undo_step()
        try:
            self.clip.apply_note_modifications(notes)
        finally:
            self.song.end_undo_step()
        self._next_read = 0
        actual = sorted(self.clip.get_selected_notes_extended(), key=lambda n: (n.start_time, n.pitch, n.note_id))
        self.log("Deluxe Mikro Manager properties pasted: sources={}; targets={}; matched={}; before={}; readback={}".format(
            len(self._property_buffer), len(ordered), min(len(ordered), len(self._property_buffer)),
            before, self._property_snapshot(actual)))
        return True

    def _property_snapshot(self, notes):
        # Bounded diagnostics on explicit Copy/Paste only, not in the feedback loop.
        return [(n.note_id, n.pitch, n.start_time) +
                tuple(getattr(n, field) for field in self.PROPERTY_FIELDS) for n in notes[:16]]
