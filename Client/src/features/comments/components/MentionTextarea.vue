<template>
  <div class="mention-editor">
    <textarea
      :id="id"
      ref="textareaRef"
      class="mention-textarea"
      :class="textareaClass"
      :value="modelValue"
      :rows="rows"
      :maxlength="maxlength"
      :placeholder="placeholder"
      @input="onInput"
      @keydown="onKeydown"
      @click="updateMentionState"
      @keyup="updateMentionState"
      @blur="onBlur"
    />

    <ul
      v-if="suggestions.length > 0"
      class="mention-suggestions"
      role="listbox"
    >
      <li
        v-for="(user, index) in suggestions"
        :key="user.id"
        class="mention-suggestion"
        :class="{ active: index === activeIndex }"
        role="option"
        @mousedown.prevent="selectUser(user)"
      >
        @{{ user.userName }}
      </li>
    </ul>
  </div>
</template>

<script setup>
import { nextTick, ref } from "vue";
import { mentionService } from "@/features/comments/api/mentionService";
import { getActiveMention } from "@/features/comments/utils/mentionText";

const props = defineProps({
  modelValue: { type: String, default: "" },
  id: { type: String, default: undefined },
  rows: { type: Number, default: 4 },
  maxlength: { type: Number, default: 2000 },
  placeholder: { type: String, default: "" },
  textareaClass: { type: String, default: "" },
  postId: { type: Number, required: true },
});

const emit = defineEmits(["update:modelValue"]);

const textareaRef = ref(null);
const suggestions = ref([]);
const activeIndex = ref(0);
const mentionStart = ref(null);
let searchTimer = null;
let searchRequestId = 0;

function onInput(event) {
  emit("update:modelValue", event.target.value);
  updateMentionState();
}

function onKeydown(event) {
  if (suggestions.value.length === 0) return;

  if (event.key === "ArrowDown") {
    event.preventDefault();
    activeIndex.value = (activeIndex.value + 1) % suggestions.value.length;
    return;
  }

  if (event.key === "ArrowUp") {
    event.preventDefault();
    activeIndex.value =
      (activeIndex.value - 1 + suggestions.value.length) % suggestions.value.length;
    return;
  }

  if (event.key === "Enter" || event.key === "Tab") {
    event.preventDefault();
    selectUser(suggestions.value[activeIndex.value]);
    return;
  }

  if (event.key === "Escape") {
    suggestions.value = [];
  }
}

function onBlur() {
  window.setTimeout(() => {
    suggestions.value = [];
  }, 120);
}

function updateMentionState() {
  const textarea = textareaRef.value;
  if (!textarea) return;

  const mention = getActiveMention(textarea.value, textarea.selectionStart ?? 0);
  if (!mention) {
    mentionStart.value = null;
    suggestions.value = [];
    return;
  }

  mentionStart.value = mention.start;
  scheduleSearch(mention.query);
}

function scheduleSearch(query) {
  window.clearTimeout(searchTimer);
  searchTimer = window.setTimeout(() => {
    searchUsers(query);
  }, 180);
}

async function searchUsers(query) {
  const requestId = ++searchRequestId;

  try {
    const response = await mentionService.search(props.postId, query);
    if (requestId !== searchRequestId) return;

    suggestions.value = response.data ?? [];
    activeIndex.value = 0;
  } catch (error) {
    if (requestId !== searchRequestId) return;
    console.warn("Failed to search mention users", error);
    suggestions.value = [];
  }
}

async function selectUser(user) {
  const textarea = textareaRef.value;
  if (!textarea || mentionStart.value == null || !user?.userName) return;

  const caret = textarea.selectionStart ?? textarea.value.length;
  const insert = `@${user.userName} `;
  const start = mentionStart.value;
  const nextValue =
    textarea.value.slice(0, start) +
    insert +
    textarea.value.slice(caret);

  emit("update:modelValue", nextValue);
  suggestions.value = [];
  mentionStart.value = null;

  await nextTick();
  const nextCaret = start + insert.length;
  textarea.focus();
  textarea.setSelectionRange(nextCaret, nextCaret);
}
</script>

<style scoped>
.mention-editor {
  position: relative;
  width: 100%;
}

.mention-textarea {
  width: 100%;
  box-sizing: border-box;
}

.mention-suggestions {
  position: absolute;
  left: 0;
  right: 0;
  top: calc(100% + 4px);
  z-index: 20;
  margin: 0;
  padding: 0.35rem 0;
  list-style: none;
  background: var(--card-bg);
  border: 1px solid var(--border-color);
  border-radius: 12px;
  box-shadow: 0 10px 24px rgba(0, 0, 0, 0.18);
  max-height: 220px;
  overflow-y: auto;
}

.mention-suggestion {
  padding: 0.55rem 0.85rem;
  cursor: pointer;
  color: var(--text-primary);
}

.mention-suggestion:hover,
.mention-suggestion.active {
  background: var(--bg-secondary);
}
</style>
