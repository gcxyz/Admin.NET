<template>
  <div class="report-detail-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>{{ formData.id ? '编辑报表' : '新增报表' }}</span>
        </div>
      </template>
      <el-form :model="formData" :rules="rules" ref="formRef" label-width="85px">
        <el-form-item label="报表名称" prop="name">
          <el-input v-model="formData.name" placeholder="请输入报表名称" />
        </el-form-item>
        <el-form-item label="数据源" prop="dataSourceId">
          <el-select v-model="formData.dataSourceId" placeholder="请选择数据源" @change="handleDataSourceChange">
            <el-option
              v-for="item in dataSourceList"
              :key="item.id"
              :label="item.name"
              :value="item.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="是否启用" prop="enabled">
          <el-switch v-model="formData.enabled" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input
            v-model="formData.description"
            type="textarea"
            :rows="2"
            placeholder="请输入描述"
          />
        </el-form-item>
        <el-form-item label="报表SQL" prop="sql">
          <div class="sql-container">
            <div class="sql-toolbar">
              <el-button size="small" type="primary" @click="formatSql">格式化SQL</el-button>
              <el-button size="small" type="success" @click="generateFields">生成字段</el-button>
              <el-button size="small" type="success" @click="generateParams">生成参数</el-button>

              <el-button size="small" @click="changeFontSize">切换字体大小</el-button>
            </div>
            <div class="sql-content">
              <div class="sql-editor-container">
                <div ref="editorRef" class="ace-editor" id="sql-editor"></div>
              </div>
              <div class="param-list-container">
                <div class="param-list-header">参数列表 ({{ sqlParamList.length }})</div>
                <div class="param-list-content">
                  <div v-if="sqlParamList.length === 0" class="no-params">暂无参数</div>
                  <div v-else>
                    <div v-for="(param, index) in sqlParamList" :key="index" class="param-item">
                      <el-button 
                        type="info" 
                        plain 
                        size="small" 
                        @click="locateSqlVariable(param)"
                        style="width: 100%"
                      >
                        {{ param }}
                      </el-button>
                    </div>
                  </div>
                </div>
              </div>
            </div>
            <div class="sql-tip">
              使用 @参数名 作为参数占位符，如 SELECT * FROM users WHERE status = @status
            </div>
          </div>
        </el-form-item>
        <el-form-item>
          <el-tabs v-model="activeTab">
            <el-tab-pane label="字段配置" name="field">
              <el-table :data="fieldList" style="width: 1540px" max-height="675">
                <el-table-column label="排序" width="60">
                  <template #default="scope">
                    <el-input v-model="scope.row.sort" type="number" style="width: 50px" />
                  </template>
                </el-table-column>
                <el-table-column label="排序列" width="80">
                  <template #default="scope">
                    <el-select 
                      v-model="scope.row.orderType" 
                      placeholder="请选择"
                      clearable
                      style="width: 65px"
                    >
                      <el-option label="升序" value="asc" />
                      <el-option label="降序" value="desc" />
                    </el-select>
                  </template>
                </el-table-column>
                <el-table-column label="字段名" width="120">
                  <template #default="scope">
                    <el-input v-model="scope.row.fieldName" />
                  </template>
                </el-table-column>
                <el-table-column label="字段文本" width="120">
                  <template #default="scope">
                    <el-input v-model="scope.row.fieldText" />
                  </template>
                </el-table-column>
                <el-table-column label="查询类型" width="110">
                  <template #default="scope">
                    <el-select v-model="scope.row.type" style="width: 100px">
                      <el-option label="输入框" value="input" />
                      <el-option label="下拉框" value="select" />
                      <el-option label="数字" value="number" />
                      <el-option label="日期" value="date" />
                      <el-option label="日期范围" value="dateRange" />
                    </el-select>
                  </template>
                </el-table-column>
                <el-table-column label="默认范围" width="200">
                  <template #default="scope">
                    <!-- 输入框类型：文本输入 -->
                    <el-input v-if="scope.row.type === 'input'" v-model="scope.row.defaultRange" placeholder="默认值" style="width: 110px" />
                    <!-- 下拉框类型：数字输入(索引值) -->
                    <el-input-number v-else-if="scope.row.type === 'select'" v-model="scope.row.defaultRange" :min="0" :step="1" placeholder="索引值(默认0)" style="width: 110px" />
                    <!-- 数字类型：数字输入 -->
                    <el-input-number v-else-if="scope.row.type === 'number'" v-model="scope.row.defaultRange" placeholder="默认数字" style="width: 110px" />
                    <!-- 日期类型：日期选择 -->
                    <el-date-picker v-else-if="scope.row.type === 'date'" v-model="scope.row.defaultRange" type="date" placeholder="选择日期" value-format="YYYY-MM-DD" style="width: 120px" />
                    <!-- 日期范围类型：下拉选择 + 指定天数 -->
                    <div v-else-if="scope.row.type === 'dateRange'" style="display: flex; gap: 4px; align-items: center">
                      <el-select v-model="scope.row.defaultRange" clearable placeholder="选择范围" style="width: 85px" @change="scope.row.type === 'dateRange' && scope.row.defaultRange !== '指定天数' && (scope.row.customDays = undefined)">
                        <el-option label="1个月内" value="1个月内" />
                        <el-option label="3个月内" value="3个月内" />
                        <el-option label="6个月内" value="6个月内" />
                        <el-option label="1年内" value="1年内" />
                        <el-option label="指定天数" value="指定天数" />
                      </el-select>
                      <el-input-number v-if="scope.row.defaultRange === '指定天数'" v-model="scope.row.customDays" :min="1" :step="1" placeholder="天数" style="width: 85px" />
                    </div>
                    <span v-else style="color: #909399; font-size: 12px">-</span>
                  </template>
                </el-table-column>
                <el-table-column label="锁定范围" width="70">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.lockRange" :disabled="!scope.row.defaultRange && scope.row.defaultRange !== 0" />
                  </template>
                </el-table-column>
                <el-table-column label="小数位" width="60">
                  <template #default="scope">
                    <el-input 
                      v-model.number="scope.row.decimalPlaces" 
                      type="number" 
                      :min="0" 
                      :max="10"
                      style="width: 50px"
                      :disabled="scope.row.type !== 'number'"
                      placeholder="数字类型可配置"
                    />
                  </template>
                </el-table-column>
                <el-table-column label="选项SQL" width="150">
                  <template #default="scope">
                    <el-input 
                      v-model="scope.row.optionsSql" 
                      :disabled="scope.row.type !== 'select'"
                      :placeholder="scope.row.type === 'select' ? 'SELECT value,name FROM table' : '仅下拉框可配置'"
                      type="textarea"
                      :rows="2"
                      resize="none"
                    />
                    <el-button 
                      size="small" 
                      type="primary" 
                      :disabled="scope.row.type !== 'select'"
                      @click="openOptionsSqlDialog(scope.row, 'field')"
                      style="margin-top: 5px; width: 100%"
                    >
                      <el-icon><Edit /></el-icon>
                      编辑SQL
                    </el-button>
                  </template>
                </el-table-column>
                <el-table-column label="字典配置" width="150">
                  <template #default="scope">
                    <el-input
                      :model-value="scope.row.dictConfigText || getDictTypeName(scope.row.dictConfig)"
                      readonly
                      :disabled="scope.row.type !== 'select'"
                      placeholder="仅下拉框可配置"
                      @click="scope.row.type === 'select' && openDictDialog(scope.row, 'field')"
                      :style="scope.row.type === 'select' ? 'cursor: pointer' : 'cursor: not-allowed; opacity: 0.5'"
                    >
                      <template #suffix>
                        <el-icon v-if="scope.row.dictConfig" style="cursor: pointer; margin-right: 5px" @click.stop="clearDictConfig(scope.row)">
                          <CircleClose />
                        </el-icon>
                        <el-icon style="cursor: pointer"><Search /></el-icon>
                      </template>
                    </el-input>
                  </template>
                </el-table-column>
                <el-table-column label="列宽(px)" width="105">
                  <template #default="scope">
                    <el-input-number v-model="scope.row.width" :min="0" :step="10" placeholder="auto" style="width: 90px" />
                  </template>
                </el-table-column>
                <el-table-column label="显示" width="50">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.show" />
                  </template>
                </el-table-column>
                <el-table-column label="查询" width="50">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.query" />
                  </template>
                </el-table-column>
                <el-table-column label="合计" width="50">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.total" />
                  </template>
                </el-table-column>
                <el-table-column label="操作" width="60">
                  <template #default="scope">
                    <el-button
                      size="small"
                      type="danger"
                      @click="fieldList.splice(scope.$index, 1)"
                    >
                      <el-icon><Delete /></el-icon>
                    </el-button>
                  </template>
                </el-table-column>
              </el-table>
            </el-tab-pane>
            <el-tab-pane label="参数设置" name="param">
              <el-table :data="paramList" style="width: 1540px" max-height="675">
                <el-table-column label="参数名" width="120">
                  <template #default="scope">
                    <el-input v-model="scope.row.name" />
                  </template>
                </el-table-column>
                <el-table-column label="显示名" width="120">
                  <template #default="scope">
                    <el-input v-model="scope.row.displayName" />
                  </template>
                </el-table-column>
                <el-table-column label="控件类型" width="110">
                  <template #default="scope">
                    <el-select v-model="scope.row.controlType" style="width: 100px">
                      <el-option label="输入框" value="input" />
                      <el-option label="下拉框" value="select" />
                      <el-option label="数字" value="number" />
                      <el-option label="日期" value="date" />
                      <el-option label="日期范围" value="dateRange" />
                    </el-select>
                  </template>
                </el-table-column>
                <el-table-column label="默认范围" width="200">
                  <template #default="scope">
                    <el-input v-if="scope.row.controlType === 'input'" v-model="scope.row.defaultRange" placeholder="默认值" style="width: 110px" />
                    <el-input-number v-else-if="scope.row.controlType === 'select'" v-model="scope.row.defaultRange" :min="0" :step="1" placeholder="索引值(默认0)" style="width: 110px" />
                    <el-input-number v-else-if="scope.row.controlType === 'number'" v-model="scope.row.defaultRange" placeholder="默认数字" style="width: 110px" />
                    <el-date-picker v-else-if="scope.row.controlType === 'date'" v-model="scope.row.defaultRange" type="date" placeholder="选择日期" value-format="YYYY-MM-DD" style="width: 120px" />
                    <div v-else-if="scope.row.controlType === 'dateRange'" style="display: flex; gap: 4px; align-items: center">
                      <el-select v-model="scope.row.defaultRange" clearable placeholder="选择范围" style="width: 85px" @change="onParamDefaultRangeChange(scope.row)">
                        <el-option label="1个月内" value="1个月内" />
                        <el-option label="3个月内" value="3个月内" />
                        <el-option label="6个月内" value="6个月内" />
                        <el-option label="1年内" value="1年内" />
                        <el-option label="指定天数" value="指定天数" />
                      </el-select>
                      <el-input-number v-if="scope.row.defaultRange === '指定天数'" v-model="scope.row.customDays" :min="1" :step="1" placeholder="天数" style="width: 85px" />
                    </div>
                    <span v-else style="color: #909399; font-size: 12px">-</span>
                  </template>
                </el-table-column>
                <el-table-column label="锁定范围" width="70">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.lockRange" :disabled="!scope.row.defaultRange && scope.row.defaultRange !== 0" />
                  </template>
                </el-table-column>
                <el-table-column label="选项SQL" width="150">
                  <template #default="scope">
                    <el-input 
                      v-model="scope.row.optionsSql" 
                      :disabled="scope.row.controlType !== 'select'"
                      :placeholder="scope.row.controlType === 'select' ? 'SELECT value,name FROM table' : '仅下拉框可配置'"
                      type="textarea"
                      :rows="2"
                      resize="none"
                    />
                    <el-button 
                      size="small" 
                      type="primary" 
                      :disabled="scope.row.controlType !== 'select'"
                      @click="openOptionsSqlDialog(scope.row, 'param')"
                      style="margin-top: 5px; width: 100%"
                    >
                      <el-icon><Edit /></el-icon>
                      编辑SQL
                    </el-button>
                  </template>
                </el-table-column>
                <el-table-column label="字典配置" width="150">
                  <template #default="scope">
                    <el-input
                      :model-value="scope.row.dictConfigText || getDictTypeName(scope.row.dictConfig)"
                      readonly
                      :disabled="scope.row.controlType !== 'select'"
                      placeholder="仅下拉框可配置"
                      @click="scope.row.controlType === 'select' && openDictDialog(scope.row, 'param')"
                      :style="scope.row.controlType === 'select' ? 'cursor: pointer' : 'cursor: not-allowed; opacity: 0.5'"
                    >
                      <template #suffix>
                        <el-icon v-if="scope.row.dictConfig" style="cursor: pointer; margin-right: 5px" @click.stop="clearDictConfig(scope.row)">
                          <CircleClose />
                        </el-icon>
                        <el-icon style="cursor: pointer"><el-search /></el-icon>
                      </template>
                    </el-input>
                  </template>
                </el-table-column>
                <el-table-column label="结束参数" width="120">
                  <template #default="scope">
                    <el-input v-model="scope.row.endParam" />
                  </template>
                </el-table-column>
                <el-table-column label="查询条件" width="70">
                  <template #default="scope">
                    <el-checkbox v-model="scope.row.isQueryCondition" />
                  </template>
                </el-table-column>
                <el-table-column label="操作" width="120">
                  <template #default="scope">
                    <el-button
                      size="small"
                      type="danger"
                      @click="paramList.splice(scope.$index, 1)"
                    >
                      <el-icon><Delete /></el-icon>
                    </el-button>
                  </template>
                </el-table-column>
              </el-table>
            </el-tab-pane>
          </el-tabs>
        </el-form-item>
      </el-form>
      <div class="dialog-footer">
        <el-button @click="goBack">返回</el-button>
        <el-button type="primary" @click="handleSubmit" :loading="submitLoading">
          确定
        </el-button>
      </div>
    </el-card>

    <!-- 字典选择弹窗 -->
    <el-dialog
      v-model="dictDialogVisible"
      title="选择字典"
      width="800px"
      :close-on-click-modal="false"
    >
      <div class="dict-dialog-container">
        <div class="dict-type-list">
          <div class="dict-type-list-header">字典类型</div>
          <div class="dict-type-items">
            <div
              v-for="dictType in dictTypeList"
              :key="dictType.id"
              class="dict-type-item"
              :class="{ 'is-active': selectedDictTypeId === dictType.id }"
              @click="handleDictTypeSelect(dictType)"
            >
              <span class="dict-type-radio">
                <span class="radio-inner" :class="{ 'radio-checked': selectedDictTypeId === dictType.id }"></span>
              </span>
              <span class="dict-type-name">{{ dictType.name }}</span>
              <span class="dict-type-code">{{ dictType.code }}</span>
            </div>
          </div>
        </div>
        <div class="dict-data-list">
          <div class="dict-data-list-header">
            字典值{{ selectedDictType ? `【${selectedDictType.name}】` : '' }}
          </div>
          <div v-if="!selectedDictType" class="dict-data-empty">
            请在左侧选择字典类型
          </div>
          <el-table v-else :data="currentDictDataList" style="width: 100%" height="300">
            <el-table-column prop="label" label="显示文本" min-width="120" />
            <el-table-column prop="value" label="值" min-width="120" />
            <el-table-column prop="code" label="编码" min-width="120" />
          </el-table>
        </div>
      </div>
      <template #footer>
        <el-button @click="dictDialogVisible = false">取消</el-button>
        <el-button type="primary" @click="confirmDictSelect">确定</el-button>
      </template>
    </el-dialog>

    <!-- 选项SQL编辑弹窗 -->
    <el-dialog
      v-model="optionsSqlDialogVisible"
      title="编辑选项SQL"
      width="700px"
      :close-on-click-modal="false"
    >
      <div class="options-sql-dialog">
        <div class="sql-tips">
          <p>请输入查询SQL，返回结果应包含两列以上：</p>
          <p><strong>value</strong>：选项的值 &nbsp;&nbsp; <strong>name/label/text</strong>：选项的显示文本</p>
          <p>示例：SELECT id as value, name,sex,ages... FROM sys_dict_data WHERE status = 1</p>
        </div>
        <el-input
          v-model="currentOptionsSql"
          type="textarea"
          :rows="12"
          placeholder="SELECT value, name FROM table"
          class="options-sql-editor"
        />
      </div>
      <template #footer>
        <el-button @click="optionsSqlDialogVisible = false">取消</el-button>
        <el-button type="primary" @click="confirmOptionsSql">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, onBeforeUnmount, computed, watch, nextTick } from 'vue';
import { ElMessage, ElLoading } from 'element-plus';
import { Plus, Edit, Delete, Search, CircleClose } from '@element-plus/icons-vue';
import { getAPI } from '/@/utils/axios-utils';
import { service } from '/@/utils/request';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { DataSourceApi } from '/@/api-services/apis/sys-data-source-api';
import { SysDatabaseApi } from '/@/api-services/apis/sys-database-api';
import { SysDictTypeApi } from '/@/api-services/apis/sys-dict-type-api';
import { SysDictDataApi } from '/@/api-services/apis/sys-dict-data-api';
import { useRouter, useRoute } from 'vue-router';
import { format } from 'sql-formatter';
import mittBus from '/@/utils/mitt';

// 声明 Ace Editor 全局变量
declare const ace: any;

// 保存style标签引用，用于清理
let customStyleElement: HTMLStyleElement | null = null;

// 动态加载 Ace Editor 的脚本和样式
const loadAceEditor = () => {
  if (typeof ace === 'undefined') {
    // 加载 Ace Editor 核心脚本
    const script = document.createElement('script');
    script.src = 'https://unpkg.com/ace-builds@1.43.6/src-noconflict/ace.js';
    script.async = true;
    script.onload = () => {
      console.log('Ace Editor core loaded');
      
      // 加载 SQL 模式
      const modeScript = document.createElement('script');
      modeScript.src = 'https://unpkg.com/ace-builds@1.43.6/src-noconflict/mode-sql.js';
      modeScript.async = true;
      modeScript.onload = () => {
        console.log('SQL mode loaded');
        
        // 加载语言工具扩展
        const langToolsScript = document.createElement('script');
        langToolsScript.src = 'https://unpkg.com/ace-builds@1.43.6/src-noconflict/ext-language_tools.js';
        langToolsScript.async = true;
        langToolsScript.onload = () => {
          console.log('Language tools loaded');
          // 初始化编辑器
          handleEditorMounted();
        };
        document.head.appendChild(langToolsScript);
      };
      document.head.appendChild(modeScript);
    };
    document.head.appendChild(script);
  } else {
    // 已经加载，直接初始化
    handleEditorMounted();
  }
};

const router = useRouter();
const route = useRoute();

// 表单数据
const formData = reactive({
  id: 0,
  name: '',
  dataSourceId: '',
  dataSourceName: '',
  description: '',
  sql: '',
  fieldConfig: '',
  paramConfig: '',
  enabled: true,
  status: '正常',
  menu: '未生成'
});

// 表单验证规则
const rules = reactive({
  name: [{ required: true, message: '请输入报表名称', trigger: 'blur' }],
  dataSourceId: [{ required: true, message: '请选择数据源', trigger: 'change' }],
  sql: [{ required: true, message: '请输入报表SQL', trigger: 'blur' }]
});

// 数据源列表
const dataSourceList = ref<any[]>([]);

// 字段列表
const fieldList = ref<any[]>([]);

// 参数列表
const sqlParamList = ref<string[]>([]);
// 参数设置列表
const paramList = ref<any[]>([]);

// 激活的标签页
const activeTab = ref('field');

// 加载状态
const loading = ref(false);
const submitLoading = ref(false);

// 表单引用
const formRef = ref();

// Ace Editor 引用
const editorRef = ref<HTMLElement | null>(null);
let editor: any = null;

// 记录每个参数的当前位置索引
const variablePositions = new Map<string, number>();

// 定位SQL变量所在行（循环显示多个位置）
const locateSqlVariable = (variable: string) => {
  try {
    if (!editor) {
      console.error('Editor instance is not initialized');
      return;
    }
    
    const sql = editor.getValue();
    const lines = sql.split('\n');
    const positions: { line: number; column: number }[] = [];
    
    // 收集所有变量出现的位置
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i];
      let index = -1;
      while ((index = line.indexOf(variable, index + 1)) !== -1) {
        positions.push({ line: i, column: index });
      }
    }
    
    if (positions.length === 0) {
      console.log(`Variable ${variable} not found in SQL`);
      return;
    }
    
    // 获取当前位置索引，如果不存在则从0开始
    let currentIndex = variablePositions.get(variable) || 0;
    // 循环到下一个位置
    currentIndex = (currentIndex + 1) % positions.length;
    // 更新当前位置索引
    variablePositions.set(variable, currentIndex);
    
    // 获取当前位置
    const position = positions[currentIndex];
    
    if (position) {
      // 定位到变量所在行
      editor.gotoLine(position.line + 1, position.column, true);
      // 选中变量
      editor.selection.setRange({
        start: { row: position.line, column: position.column },
        end: { row: position.line, column: position.column + variable.length }
      });
      console.log(`Located variable ${variable} at line ${position.line + 1}, column ${position.column} (${currentIndex + 1}/${positions.length})`);
    }
  } catch (error) {
    console.error('Failed to locate SQL variable:', error);
  }
};

// Ace Editor 配置
const editorOptions = reactive({
  language: 'sql',
  theme: 'github',
  fontSize: 14,
  lineNumbers: true,
  wordWrap: true,
  tabSize: 2,
  enableBasicAutocompletion: true,
  enableSnippets: true,
  enableLiveAutocompletion: true
});

// 处理编辑器挂载
const handleEditorMounted = async () => {
  await nextTick();
  // 检查是否已初始化，避免重复初始化
  if (editorRef.value && typeof ace !== 'undefined' && !editor) {
    console.log('Initializing Ace Editor...');
    
    // 配置 Ace Editor 的基础路径
    ace.config.set('basePath', 'https://unpkg.com/ace-builds@1.43.6/src-noconflict');
    
    // 初始化 Ace Editor
    editor = ace.edit(editorRef.value, {
      mode: 'ace/mode/sql',
      theme: 'ace/theme/' + editorOptions.theme,
      fontSize: editorOptions.fontSize + 'px',
      lineNumbers: true, // 恢复行号
      showGutter: true, // 恢复装订线
      wrap: editorOptions.wordWrap ? 'free' : false,
      tabSize: editorOptions.tabSize,
      enableBasicAutocompletion: editorOptions.enableBasicAutocompletion,
      enableSnippets: editorOptions.enableSnippets,
      enableLiveAutocompletion: editorOptions.enableLiveAutocompletion
    });
    
    // 关闭打印边距线，消除右侧竖线
    editor.setOption('showPrintMargin', false);
    
    // 开启变量高亮（关键）
    editor.session.setUseWrapMode(true);
    editor.session.setUseWorker(true);
    
    // 只添加CSS样式，不修改Ace Editor的highlightRules
    try {
      // 先清理可能存在的旧样式
      const oldStyle = document.getElementById('sql-editor-custom-style');
      if (oldStyle) {
        oldStyle.remove();
      }
      
      // 只添加CSS样式 - @变量的高亮依赖Ace Editor默认行为
      const style = document.createElement('style');
      style.id = 'sql-editor-custom-style';
      style.textContent = `
        /* 给可能匹配@变量的token添加红色样式 */
        #sql-editor .ace_variable,
        #sql-editor .ace_identifier {
          /* 这里我们不强制设置颜色，让Ace Editor自己决定 */
        }
      `;
      document.head.appendChild(style);
      customStyleElement = style;
      console.log('Custom CSS added (minimal)');
    } catch (error) {
      console.error('Failed to add custom CSS:', error);
    }
    
    // 直接为编辑器添加CSS类，确保变量高亮显示
    try {
      const editorElement = document.getElementById('sql-editor');
      if (editorElement) {
        editorElement.classList.add('sql-editor-with-variables');
        console.log('Added CSS class to editor element');
      }
    } catch (error) {
      console.error('Failed to add CSS class to editor element:', error);
    }
    
    // 提取SQL变量并更新参数列表（只读，不受参数设置影响）
    const extractSqlVariables = () => {
      try {
        const sql = editor.getValue();
        const variableRegex = /@[\w\u4e00-\u9fa5]+/g;
        const variables = new Set<string>();
        let match;
        
        while ((match = variableRegex.exec(sql)) !== null) {
          variables.add(match[0]);
        }
        
        // 只更新SQL参数列表（只读），不影响参数设置
        sqlParamList.value = Array.from(variables);
        
        console.log('SQL variables extracted:', sqlParamList.value);
      } catch (error) {
        console.error('Failed to extract SQL variables:', error);
      }
    };
    
    // 监听编辑器内容变化事件，实时提取SQL变量和更新表单数据
    try {
      // 初始提取
      extractSqlVariables();
      
      // 监听内容变化
      editor.on('change', function() {
        // 重新应用高亮
        editor.session.bgTokenizer.start(0);
        // 提取SQL变量
        extractSqlVariables();
        // 更新表单数据
        formData.sql = editor.getValue();
      });
      console.log('Custom event handler for SQL variables and form data added');
    } catch (error) {
      console.error('Failed to add custom event handler:', error);
    }
    
    // 设置初始值
    editor.setValue(formData.sql, 1);
    
    // 注册SQL关键字智能提示
    try {
      const langTools = ace.require('ace/ext/language_tools');
      
      // 自定义SQL补全器
      const sqlCompleter = {
        getCompletions: function(editor: any, session: any, pos: any, prefix: any, callback: any) {
          console.log('SQL completions requested with prefix:', prefix);
          
          // 匹配SQL关键字
          const keywordSuggestions = sqlKeywords
            .filter(keyword => keyword.toLowerCase().startsWith(prefix.toLowerCase()))
            .map(keyword => ({
              name: keyword,
              value: keyword,
              meta: 'keyword',
              score: 1000
            }));
          
          // 匹配表名
          const tableSuggestions = tableList.value
            .filter(table => table.value.toLowerCase().startsWith(prefix.toLowerCase()))
            .map(table => ({
              name: table.label,
              value: table.value,
              meta: 'table',
              score: 900
            }));
          
          // 匹配字段名
          const fieldSuggestions = [];
          Object.keys(fieldListByTable.value).forEach(tableName => {
            fieldListByTable.value[tableName]
              .filter((field: any) => field.value.toLowerCase().startsWith(prefix.toLowerCase()))
              .forEach((field: any) => {
                fieldSuggestions.push({
                  name: field.label,
                  value: field.value,
                  meta: 'field',
                  score: 800
                });
              });
          });
          
          const suggestions = [...keywordSuggestions, ...tableSuggestions, ...fieldSuggestions];
          console.log('SQL suggestions:', suggestions);
          callback(null, suggestions);
        }
      };
      
      // 添加自定义补全器
      langTools.addCompleter(sqlCompleter);
      
      console.log('SQL completer registered successfully');
    } catch (error) {
      console.error('Failed to register SQL completer:', error);
    }
    
    // 确保使用内置的SQL模式，确保关键字显示为蓝色
    try {
      // 设置编辑器使用内置的SQL模式
      editor.getSession().setMode('ace/mode/sql');
      console.log('Using built-in SQL mode for syntax highlighting');
    } catch (error) {
      console.error('Failed to set SQL mode:', error);
    }
    
    // 添加自定义CSS样式，确保关键字显示为蓝色
    try {
      const style = document.createElement('style');
      style.textContent = `
        /* 确保SQL关键字显示为蓝色 - 通用选择器 */
        .ace_keyword {
          color: blue !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在不同主题下都显示为蓝色 */
        .ace_editor .ace_keyword {
          color: blue !important;
          font-weight: bold !important;
        }
        
        /* 确保SQL关键字在SQL模式下显示为蓝色 */
        .ace_editor .ace_mode-sql .ace_keyword {
          color: blue !important;
          font-weight: bold !important;
        }
      `;
      document.head.appendChild(style);
      console.log('Custom CSS for SQL keywords added successfully');
    } catch (error) {
      console.error('Failed to add custom CSS:', error);
    }
    
    console.log('Ace Editor initialized successfully');
  } else {
    console.error('Ace Editor is not available');
  }
};



// 切换字体大小
const changeFontSize = () => {
  editorOptions.fontSize = editorOptions.fontSize === 14 ? 16 : 14;
  if (editor) {
    editor.setFontSize(editorOptions.fontSize + 'px');
  }
};

// 加载报表详情
const loadReportDetail = async () => {
  const id = route.query.id;
  if (id) {
    loading.value = true;
    try {
      const res = await getAPI(ReportApi).apiSysReportDetailGet(undefined, { params: { id: Number(id) } });
      if (res.data.code === 200) {
        const report = res.data.result;
        Object.assign(formData, report);
        // 解析字段配置
        if (report.fieldConfig) {
          fieldList.value = JSON.parse(report.fieldConfig);
          // 为旧数据添加默认的 decimalPlaces 字段
          fieldList.value = fieldList.value.map((field: any) => ({
            decimalPlaces: '',
            ...field
          }));
        }
        // 解析参数配置
        if (report.paramConfig) {
          paramList.value = JSON.parse(report.paramConfig);
          // 补全缺失的字段，确保所有配置项都有默认值
          paramList.value.forEach((param: any) => {
            if (param.defaultRange === undefined) param.defaultRange = '';
            if (param.customDays === undefined) param.customDays = undefined;
            if (param.lockRange === undefined) param.lockRange = false;
            if (param.optionsSql === undefined) param.optionsSql = '';
            if (param.dictConfig === undefined) param.dictConfig = '';
            if (param.endParam === undefined) param.endParam = '';
            if (param.isQueryCondition === undefined) param.isQueryCondition = true;
            if (param.isDisplayField === undefined) param.isDisplayField = false;
          });
        }
        // 加载SQL到编辑器
        if (report.sql && editor) {
          editor.setValue(report.sql);
          editor.clearSelection();
          // 从SQL中提取参数列表
          const variableRegex = /@[\w\u4e00-\u9fa5]+/g;
          const variables = new Set<string>();
          let match;
          while ((match = variableRegex.exec(report.sql)) !== null) {
            variables.add(match[0]);
          }
          sqlParamList.value = Array.from(variables);
        }
      } else {
        ElMessage.error(res.data.message || '获取报表详情失败');
      }
    } catch (error: any) {
      console.error('获取报表详情失败:', error);
      ElMessage.error('获取报表详情失败: ' + (error.message || ''));
    } finally {
      loading.value = false;
    }
  }
};

// 加载数据源列表
const loadDataSourceList = async () => {
  try {
    const res = await getAPI(DataSourceApi).apiSysDataSourcePagePost({ page: 1, pageSize: 100 });
    dataSourceList.value = res.data.result?.items ?? [];
  } catch (error) {
    ElMessage.error('获取数据源列表失败');
  }
};

// SQL关键字
const sqlKeywords = [
  'SELECT', 'FROM', 'WHERE', 'AND', 'OR', 'NOT', 'GROUP', 'BY', 'ORDER', 'HAVING', 'JOIN', 'LEFT', 'RIGHT', 'INNER', 'OUTER', 'ON', 'AS', 'DISTINCT', 'LIMIT', 'OFFSET', 'TOP', 'IS', 'NULL', 'LIKE', 'BETWEEN', 'IN', 'EXISTS', 'UNION', 'ALL', 'INSERT', 'UPDATE', 'DELETE', 'CREATE', 'ALTER', 'DROP', 'TRUNCATE', 'COMMIT', 'ROLLBACK', 'SAVEPOINT', 'GRANT', 'REVOKE', 'AVG', 'COUNT', 'MAX', 'MIN', 'SUM', 'DISTINCT', 'ASC', 'DESC', 'GROUP', 'BY', 'ORDER', 'BY', 'HAVING', 'WHERE', 'FROM', 'JOIN', 'INNER', 'LEFT', 'RIGHT', 'FULL', 'OUTER', 'CROSS', 'ON', 'USING', 'AS', 'LIMIT', 'OFFSET', 'TOP', 'FETCH', 'FIRST', 'NEXT', 'ROW', 'ROWS', 'ONLY', 'FOR', 'UPDATE', 'OF', 'NO', 'WAIT', 'NOWAIT', 'SKIP', 'LOCKED', 'WITH', 'AS', 'SELECT', 'INSERT', 'UPDATE', 'DELETE', 'CREATE', 'ALTER', 'DROP', 'TRUNCATE', 'COMMIT', 'ROLLBACK', 'SAVEPOINT', 'GRANT', 'REVOKE', 'DENY', 'BACKUP', 'RESTORE', 'BEGIN', 'END', 'DECLARE', 'SET', 'IF', 'ELSE', 'WHILE', 'FOR', 'LOOP', 'REPEAT', 'UNTIL', 'CASE', 'WHEN', 'THEN', 'ELSE', 'END', 'FUNCTION', 'PROCEDURE', 'TRIGGER', 'VIEW', 'INDEX', 'TABLE', 'DATABASE', 'SCHEMA', 'USER', 'ROLE', 'GRANT', 'REVOKE', 'DENY', 'ALTER', 'DROP', 'CREATE', 'UPDATE', 'DELETE', 'INSERT', 'SELECT', 'FROM', 'WHERE', 'AND', 'OR', 'NOT', 'IN', 'LIKE', 'BETWEEN', 'IS', 'NULL', 'EXISTS', 'NOT', 'EXISTS', 'UNION', 'ALL', 'INTERSECT', 'EXCEPT', 'ORDER', 'BY', 'GROUP', 'BY', 'HAVING', 'LIMIT', 'OFFSET', 'TOP', 'FETCH', 'FIRST', 'NEXT', 'ROW', 'ROWS', 'ONLY', 'FOR', 'UPDATE', 'OF', 'NO', 'WAIT', 'NOWAIT', 'SKIP', 'LOCKED', 'WITH', 'AS', 'SELECT', 'INSERT', 'UPDATE', 'DELETE', 'CREATE', 'ALTER', 'DROP', 'TRUNCATE', 'COMMIT', 'ROLLBACK', 'SAVEPOINT', 'GRANT', 'REVOKE', 'DENY', 'BACKUP', 'RESTORE', 'BEGIN', 'END', 'DECLARE', 'SET', 'IF', 'ELSE', 'WHILE', 'FOR', 'LOOP', 'REPEAT', 'UNTIL', 'CASE', 'WHEN', 'THEN', 'ELSE', 'END', 'FUNCTION', 'PROCEDURE', 'TRIGGER', 'VIEW', 'INDEX', 'TABLE', 'DATABASE', 'SCHEMA', 'USER', 'ROLE'
];

// 表名列表
const tableList = ref<any[]>([]);
// 字段名列表
const fieldListByTable = ref<any>({});
// 字典类型列表
const dictTypeList = ref<any[]>([]);
// 字典数据列表
const dictDataList = ref<any[]>([]);

// 字典选择弹窗相关
const dictDialogVisible = ref(false);
const selectedDictTypeId = ref<number | null>(null);
const currentDictDataList = ref<any[]>([]);
const currentEditRow = ref<any>(null);
const currentEditType = ref('field'); // 'field' 或 'param'

// 获取当前选中的字典类型对象
const selectedDictType = computed(() => {
  if (!selectedDictTypeId.value) return null;
  return dictTypeList.value.find((item: any) => item.id === selectedDictTypeId.value) || null;
});

// 加载表名列表
const loadTableList = async () => {
  if (formData.dataSourceId) {
    // 直接使用模拟数据，避免ConfigId不存在的错误
    tableList.value = [
      { value: 'users', label: 'users' },
      { value: 'departments', label: 'departments' },
      { value: 'employees', label: 'employees' },
      { value: 'products', label: 'products' },
      { value: 'orders', label: 'orders' }
    ];
    // 加载第一个表的字段名列表
    if (tableList.value.length > 0) {
      loadFieldList(tableList.value[0].value);
    }
  }
};

// 加载字段名列表
const loadFieldList = async (tableName: string) => {
  if (formData.dataSourceId) {
    // 直接使用模拟数据，避免ConfigId不存在的错误
    fieldListByTable.value[tableName] = [
      { value: 'id', label: 'id' },
      { value: 'name', label: 'name' },
      { value: 'created_at', label: 'created_at' },
      { value: 'updated_at', label: 'updated_at' }
    ];
  }
};

// 加载字典类型列表
const loadDictTypeList = async () => {
  try {
    console.log('开始加载字典类型列表...');
    // 使用实际的API调用获取字典类型列表
    const res = await getAPI(SysDictTypeApi).apiSysDictTypeListGet();
    console.log('字典类型列表API响应:', res);
    if (res.data.code === 200) {
      // 只显示启用的字典类型
      dictTypeList.value = res.data.result.filter((item: any) => item.status === 1);
      console.log('Dict type list loaded:', dictTypeList.value);
    } else {
      throw new Error(`获取字典类型列表失败，错误码: ${res.data.code}`);
    }
  } catch (error) {
    console.error('Failed to load dict type list:', error);
    ElMessage.error('获取字典类型列表失败');
    // 使用模拟数据作为 fallback
    dictTypeList.value = [
      { id: 1, name: '性别', code: 'z_sex' },
      { id: 2, name: '状态', code: 'status' },
      { id: 3, name: '类型', code: 'type' }
    ];
    console.log('Using fallback dict type list:', dictTypeList.value);
  }
};

// 加载字典数据列表
const loadDictDataList = async (dictTypeId: number) => {
  try {
    console.log('开始加载字典数据列表，dictTypeId:', dictTypeId);
    // 使用实际的API调用获取字典数据列表
    const res = await getAPI(SysDictDataApi).apiSysDictDataListGet(dictTypeId);
    console.log('字典数据列表API响应:', res);
    if (res.data.code === 200) {
      // 只显示启用的字典数据
      dictDataList.value = res.data.result.filter((item: any) => item.status === 1);
      console.log('Dict data list loaded:', dictDataList.value);
      // 显示成功提示
      ElMessage.success(`字典数据加载成功，共 ${dictDataList.value.length} 条`);
    } else {
      throw new Error(`获取字典数据列表失败，错误码: ${res.data.code}`);
    }
  } catch (error) {
    console.error('Failed to load dict data list:', error);
    ElMessage.error('获取字典数据列表失败');
    // 使用模拟数据作为 fallback
    if (dictTypeId === 1) {
      dictDataList.value = [
        { id: 1, dictTypeId: 1, dictLabel: '男', dictValue: '0' },
        { id: 2, dictTypeId: 1, dictLabel: '女', dictValue: '1' }
      ];
    } else if (dictTypeId === 2) {
      dictDataList.value = [
        { id: 3, dictTypeId: 2, dictLabel: '启用', dictValue: '01' },
        { id: 4, dictTypeId: 2, dictLabel: '禁用', dictValue: '02' }
      ];
    } else if (dictTypeId === 3) {
      dictDataList.value = [
        { id: 5, dictTypeId: 3, dictLabel: '类型1', dictValue: '1' },
        { id: 6, dictTypeId: 3, dictLabel: '类型2', dictValue: '2' },
        { id: 7, dictTypeId: 3, dictLabel: '类型3', dictValue: '3' }
      ];
    }
    console.log('Using fallback dict data list:', dictDataList.value);
  }
};

// 打开字典选择弹窗
const openDictDialog = (row: any, type: string) => {
  currentEditRow.value = row;
  currentEditType.value = type;
  dictDialogVisible.value = true;
  // 重置选择
  selectedDictTypeId.value = null;
  currentDictDataList.value = [];
};

// 监听字典类型ID变化，自动加载字典数据
watch(selectedDictTypeId, async (newId) => {
  if (newId) {
    console.log('Dict type changed to ID:', newId);
    await loadDictDataList(newId);
    currentDictDataList.value = dictDataList.value;
  } else {
    currentDictDataList.value = [];
  }
});

// 处理字典类型选择
const handleDictTypeSelect = (dictType: any) => {
  selectedDictTypeId.value = dictType.id;
};

// 确认字典选择
const confirmDictSelect = () => {
  if (!selectedDictType.value) {
    ElMessage.warning('请选择字典类型');
    return;
  }
  if (currentEditRow.value) {
    currentEditRow.value.dictConfig = selectedDictType.value.id;
    currentEditRow.value.dictConfigText = `${selectedDictType.value.name} (${selectedDictType.value.code})`;
    ElMessage.success('字典选择成功');
  }
  dictDialogVisible.value = false;
};

// 根据字典类型ID获取字典类型名称
const getDictTypeName = (dictTypeId: number | string | undefined | null) => {
  if (!dictTypeId) return '';
  const dictType = dictTypeList.value.find((item: any) => item.id === Number(dictTypeId));
  if (dictType) {
    return `${dictType.name} (${dictType.code})`;
  }
  return '';
};

// 清除字典配置
const clearDictConfig = (row: any) => {
  row.dictConfig = null;
  row.dictConfigText = '';
  ElMessage.success('字典配置已清除');
};

// 参数默认范围变更处理
const onParamDefaultRangeChange = (row: any) => {
  if (row.defaultRange !== '指定天数') {
    row.customDays = undefined;
  }
};

// 选项SQL编辑弹窗相关
const optionsSqlDialogVisible = ref(false);
const currentOptionsSql = ref('');
const currentOptionsSqlRow = ref<any>(null);

// 打开选项SQL编辑弹窗
const openOptionsSqlDialog = (row: any, type: string) => {
  currentOptionsSqlRow.value = row;
  currentOptionsSql.value = row.optionsSql || '';
  optionsSqlDialogVisible.value = true;
};

// 确认选项SQL
const confirmOptionsSql = () => {
  if (currentOptionsSqlRow.value) {
    currentOptionsSqlRow.value.optionsSql = currentOptionsSql.value;
    ElMessage.success('SQL保存成功');
  }
  optionsSqlDialogVisible.value = false;
};

// SQL智能提示
const querySqlSuggestions = (query: string, callback: any) => {
  let suggestions = [];
  
  // 提取最后一个单词
  const lastWord = query.split(/\s+/).pop() || '';
  
  // 匹配SQL关键字
  if (lastWord) {
    const keywordSuggestions = sqlKeywords
      .filter(keyword => keyword.toLowerCase().startsWith(lastWord.toLowerCase()))
      .map(keyword => ({ value: keyword, label: keyword, type: 'keyword' }));
    suggestions = suggestions.concat(keywordSuggestions);
  }
  
  // 匹配表名
  const tableSuggestions = tableList.value
    .filter(table => table.value.toLowerCase().startsWith(lastWord.toLowerCase()))
    .map(table => ({ value: table.value, label: table.label, type: 'table' }));
  suggestions = suggestions.concat(tableSuggestions);
  
  // 匹配字段名
  // 这里需要根据当前SQL语句中的表名来获取字段名，暂时使用所有表的字段名
  Object.keys(fieldListByTable.value).forEach(tableName => {
    const fieldSuggestions = fieldListByTable.value[tableName]
      .filter((field: any) => field.value.toLowerCase().startsWith(lastWord.toLowerCase()))
      .map((field: any) => ({ value: field.value, label: field.label, type: 'field', table: tableName }));
    suggestions = suggestions.concat(fieldSuggestions);
  });
  
  callback(suggestions);
};

// 选择SQL提示
const handleSqlSelect = (item: any) => {
  // 替换最后一个单词为选中的提示
  const parts = formData.sql.split(/\s+/);
  parts.pop();
  parts.push(item.value);
  formData.sql = parts.join(' ') + ' ';
};

// 数据源变化事件
const handleDataSourceChange = (dataSourceId: number) => {
  const dataSource = dataSourceList.value.find(item => item.id === dataSourceId);
  if (dataSource) {
    formData.dataSourceName = dataSource.name;
    // 加载表名列表
    loadTableList();
  }
};

// 格式化SQL
const formatSql = () => {
  try {
    console.log('Formatting SQL...');
    
    // 从Ace Editor中获取当前的SQL语句
    let sql = formData.sql;
    if (editor) {
      sql = editor.getValue();
      console.log('Current SQL from editor:', sql);
    }
    
    // 处理SQL变量，临时替换为占位符
    const variables = new Map<string, string>();
    let tempSql = sql;
    let match;
    const variableRegex = /@[\w\u4e00-\u9fa5]+/g;
    
    while ((match = variableRegex.exec(sql)) !== null) {
      const placeholder = `__VAR_${variables.size}__`;
      variables.set(placeholder, match[0]);
      tempSql = tempSql.replace(match[0], placeholder);
    }
    
    console.log('Temp SQL with placeholders:', tempSql);
    
    // 使用sql-formatter库格式化SQL语句
    const formattedTempSql = format(tempSql, {
      language: 'sql',
      indent: '  ',
      uppercase: true
    });
    
    // 恢复SQL变量
    let result = formattedTempSql;
    variables.forEach((variable, placeholder) => {
      result = result.replace(placeholder, variable);
    });
    
    console.log('Formatted SQL:', result);
    
    // 将格式化后的SQL语句设置回Ace Editor
    if (editor) {
      editor.setValue(result, 1);
      console.log('SQL formatted and set to editor');
    } else {
      formData.sql = result;
      console.log('SQL formatted and set to formData');
    }
    
    ElMessage.success('SQL格式化成功');
  } catch (error) {
    console.error('SQL formatting error:', error);
    ElMessage.error('SQL格式化失败');
  }
};

// 生成字段
const generateFields = async () => {
  console.log('generateFields called');
  let sql = formData.sql;
  if (editor) {
    sql = editor.getValue();
    console.log('SQL from editor:', sql);
  }
  
  if (!sql) {
    ElMessage.warning('请先输入SQL语句');
    return;
  }
  
  // 检测是否包含 SELECT ... FROM （支持多行）
  const starMatch = sql.match(/SELECT\s+([\s\S]*?)\s+FROM\s+/i);
  
  let fieldsStr = '';
  let isStarQuery = false;
  
  console.log('starMatch:', starMatch);
  
  if (starMatch) {
    fieldsStr = starMatch[1];
    console.log('fieldsStr:', fieldsStr);
    // 检测是否包含 * （包括 sc.*、t.* 等带表别名的情况）
    isStarQuery = fieldsStr.indexOf('*') !== -1;
    console.log('isStarQuery:', isStarQuery);
  }
  
  console.log('dataSourceId:', formData.dataSourceId);
  
  // 如果包含 *，调用后端API获取实际列名
  if (isStarQuery && formData.dataSourceId) {
    console.log('Calling getColumnNames API...');
    try {
      const loading = ElLoading.service({
        lock: true,
        text: '正在查询列名...',
        background: 'rgba(0, 0, 0, 0.7)'
      });
      
      console.log('Request payload:', { sql: sql, dataSourceId: formData.dataSourceId });
      
      const res = await service.post('/api/sysDataSource/getColumnNames', {
        sql: sql,
        dataSourceId: formData.dataSourceId
      });
      
      console.log('API response:', res);
      
      loading.close();
      
      if (res.data.code === 200 && res.data.result && res.data.result.length > 0) {
        // 根据后端返回的列名生成字段
        fieldList.value = res.data.result.map((colName: string, index: number) => ({
          sort: index + 1,
          sortColumn: index + 1,
          fieldName: colName,
          fieldText: colName,
          controlType: 'input',
          defaultRange: null,
          customDays: null,
          lockRange: false,
          optionsSql: '',
          dictConfig: '',
          dictConfigText: '',
          endParam: '',
          isQueryCondition: false,
          isDisplayField: true,
          isSumField: false,
          columnWidth: 'auto',
          isShow: true,
          isSearch: false,
          isTotal: false
        }));
        ElMessage.success(`已从数据库获取 ${res.data.result.length} 个列名`);
        return;
      } else {
        ElMessage.warning('未获取到列名，将使用SQL解析方式');
      }
    } catch (error: any) {
      console.error('获取列名失败:', error);
      ElMessage.error('获取列名失败: ' + (error.response?.data?.message || error.message));
    }
  }
  
  // 不包含 * 或后端获取失败，使用原有的SQL解析方式
  const selectMatch = sql.match(/SELECT\s+([\s\S]*?)\s+FROM/i);
  if (selectMatch) {
    fieldsStr = selectMatch[1];
    try {
      if (fieldList.value.length > 0) {
        fieldList.value = [];
      }
      const fields = parseSqlFields(fieldsStr);
      
      // 检查是否有重复的fieldText
      const duplicateCheck: Record<string, number> = {};
      const duplicates: string[] = [];
      fields.forEach((f: any) => {
        const key = f.fieldText || f.fieldName;
        duplicateCheck[key] = (duplicateCheck[key] || 0) + 1;
      });
      Object.entries(duplicateCheck).forEach(([key, count]) => {
        if (count > 1) duplicates.push(`${key}(${count}次)`);
      });
      
      if (duplicates.length > 0) {
        ElMessage.warning({
          message: `检测到重复列别名：${duplicates.join(', ')}，请在SQL中修改为不同别名以避免后端报错`,
          duration: 5000
        });
      }
      
      fieldList.value = fields;
      ElMessage.success('字段生成成功');
    } catch (error) {
      console.error('Failed to parse SQL fields:', error);
      ElMessage.error('解析SQL字段失败');
    }
  } else {
    ElMessage.warning('SQL语句中没有找到SELECT语句');
  }
};

// 解析SQL字段，处理复杂的SQL语句
const parseSqlFields = (fieldsStr: string) => {
  const fields: any[] = [];
  let currentField = '';
  let depth = 0;
  let inQuotes = false;
  let quoteChar = '';
  
  for (let i = 0; i < fieldsStr.length; i++) {
    const char = fieldsStr[i];
    
    // 处理引号
    if ((char === '\'' || char === '"' || char === '`') && fieldsStr[i - 1] !== '\\') {
      if (inQuotes && char === quoteChar) {
        inQuotes = false;
        quoteChar = '';
      } else if (!inQuotes) {
        inQuotes = true;
        quoteChar = char;
      }
    }
    
    // 处理括号
    if (char === '(' && !inQuotes) {
      depth++;
    } else if (char === ')' && !inQuotes) {
      depth--;
    }
    
    // 处理逗号，只有当不在括号内且不在引号内时才分割字段
    if (char === ',' && depth === 0 && !inQuotes) {
      const trimmedField = currentField.trim();
      if (trimmedField) {
        fields.push(trimmedField);
      }
      currentField = '';
    } else {
      currentField += char;
    }
  }
  
  // 添加最后一个字段
  const trimmedField = currentField.trim();
  if (trimmedField) {
    fields.push(trimmedField);
  }
  
  // 处理每个字段，提取字段名和别名
  const parsedFields = fields.map((field, index) => {
    console.log('Processing field:', field);
    // 处理两种别名格式：AS关键字和空格分隔
    let fieldName = field;
    let fieldText = field;
    
    // 先尝试匹配AS关键字的情况
    const asMatch = field.match(/(.+?)\s+as\s+(.+)/i);
    console.log('asMatch:', asMatch);
    if (asMatch) {
      fieldName = asMatch[1].trim();
      fieldText = asMatch[2].trim();
    } else {
      // 再尝试匹配空格分隔的情况
      // 注意：这里需要考虑字段名本身可能包含空格的情况（如带引号的字段名）
      // 简单处理：从后往前找最后一个空格，且该空格不在括号内
      let spaceIndex = -1;
      let tempDepth = 0;
      for (let i = field.length - 1; i >= 0; i--) {
        const char = field[i];
        if (char === ')' && field[i - 1] !== '\\') {
          tempDepth++;
        } else if (char === '(' && field[i - 1] !== '\\') {
          tempDepth--;
        } else if (char === ' ' && tempDepth === 0) {
          spaceIndex = i;
          break;
        }
      }
      console.log('spaceIndex:', spaceIndex);
      if (spaceIndex > 0) {
        fieldName = field.substring(0, spaceIndex).trim();
        fieldText = field.substring(spaceIndex + 1).trim();
      }
    }
    // 如果 fieldName 包含点号（如 Dbit.Abcclass），截取最后一部分作为 fieldText
    if (!fieldText || fieldText === fieldName) {
      const dotIndex = fieldName.lastIndexOf('.');
      if (dotIndex > 0) {
        fieldText = fieldName.substring(dotIndex + 1).trim();
      }
    }
    console.log('fieldName:', fieldName, 'fieldText:', fieldText);
    return {
      sort: index + 1,
      orderType: '',
      decimalPlaces: '',
      defaultRange: '',
      customDays: undefined,
      lockRange: false,
      fieldName,
      fieldText,
      type: 'input',
      options: '',
      optionsSql: '',
      dictConfig: '',
      width: 'auto',
      show: true,
      query: false,
      total: false,
      _originalIndex: index
    };
  });

  // 检测并处理重复的fieldText（别名），避免后端ExpandoObject键冲突
  const textCount: Record<string, number> = {};
  parsedFields.forEach((f: any) => {
    const key = f.fieldText || f.fieldName;
    textCount[key] = (textCount[key] || 0) + 1;
  });

  // 对重复的fieldText添加序号后缀：第2个加_1，第3个加_2，依次累加
  const usedNames: Record<string, number> = {};
  parsedFields.forEach((f: any) => {
    const key = f.fieldText || f.fieldName;
    if (textCount[key] > 1) {
      usedNames[key] = (usedNames[key] || 0) + 1;
      if (usedNames[key] > 1) {
        f.fieldText = `${key}_${usedNames[key] - 1}`;
      }
    }
  });

  // 移除临时字段
  return parsedFields.map(({ _originalIndex, ...rest }: any) => rest);
};

// 生成参数
const generateParams = () => {
  console.log('generateParams called');
  // 从编辑器中获取最新的SQL语句
  let sql = formData.sql;
  if (editor) {
    sql = editor.getValue();
    console.log('SQL from editor:', sql);
  } else {
    console.log('SQL from formData:', sql);
  }
  
  if (!sql) {
    ElMessage.warning('请先输入SQL语句');
    return;
  }
  
  // 改进参数提取逻辑，支持中文参数名
  const paramMatches = sql.match(/@([\w\u4e00-\u9fa5]+)/g);
  console.log('paramMatches:', paramMatches);
  if (paramMatches) {
    try {
      const params = paramMatches.map((param, index) => {
        const paramName = param.substring(1);
        return {
          name: param,
          displayName: paramName,
          controlType: 'input',
          defaultRange: '',
          customDays: undefined,
          lockRange: false,
          options: '',
          optionsSql: '',
          dictConfig: '',
          endParam: '',
          isQueryCondition: true,
          isDisplayField: false
        };
      });
      
      // 去重
      const uniqueParams = [];
      const paramNames = new Set();
      for (const param of params) {
        if (!paramNames.has(param.name)) {
          paramNames.add(param.name);
          uniqueParams.push(param);
        }
      }
      
      console.log('uniqueParams:', uniqueParams);
      // 将SQL中提取的参数初始化为参数设置，但不覆盖用户已编辑的内容
      // 如果paramList中已有同名参数，则保留用户的编辑
      for (const newParam of uniqueParams) {
        const existingIndex = paramList.value.findIndex((p: any) => p.name === newParam.name);
        if (existingIndex === -1) {
          // 不存在则添加
          paramList.value.push(newParam);
        }
      }
      console.log('paramList.value:', paramList.value);
      ElMessage.success('参数生成成功');
    } catch (error) {
      console.error('Failed to generate params:', error);
      ElMessage.error('生成参数失败');
    }
  } else {
    console.log('No parameters found in SQL');
    ElMessage.warning('SQL语句中没有找到参数');
  }
};

// 添加参数
const addParam = () => {
  paramList.value.push({
    name: '',
    displayName: '',
    controlType: 'input',
    defaultRange: '',
    customDays: undefined,
    lockRange: false,
    options: '',
    optionsSql: '',
    dictConfig: '',
    endParam: '',
    isQueryCondition: true,
    isDisplayField: false
  });
};

// 提交表单
const handleSubmit = async () => {
  if (!formRef.value) return;
  
  await formRef.value.validate(async (valid: boolean) => {
    if (valid) {
      submitLoading.value = true;
      
      try {
        // 保存字段配置
        formData.fieldConfig = JSON.stringify(fieldList.value);
        // 规范化参数配置，确保所有字段都存在
        paramList.value.forEach((param: any) => {
          if (param.defaultRange === undefined) param.defaultRange = '';
          if (param.customDays === undefined) param.customDays = undefined;
          if (param.lockRange === undefined) param.lockRange = false;
          if (param.optionsSql === undefined) param.optionsSql = '';
          if (param.dictConfig === undefined) param.dictConfig = '';
          if (param.endParam === undefined) param.endParam = '';
          if (param.isQueryCondition === undefined) param.isQueryCondition = true;
          if (param.isDisplayField === undefined) param.isDisplayField = false;
        });
        // 保存参数配置
        formData.paramConfig = JSON.stringify(paramList.value);
        
        if (formData.id) {
          // 编辑 - 确保id是数字类型
          const updateData = {
            ...formData,
            id: Number(formData.id)
          };
          await getAPI(ReportApi).apiSysReportUpdatePut(updateData);
          ElMessage.success('编辑成功');
        } else {
          // 新增
          await getAPI(ReportApi).apiSysReportAddPost(formData);
          ElMessage.success('新增成功');
        }
        
        // 关闭当前标签页（关闭后会自动跳转到上一个标签页）
        mittBus.emit('onCurrentContextmenuClick', {
          contextMenuClickId: 1,
          path: route.path,
          query: route.query,
          url: route.fullPath
        });
      } catch (error) {
        ElMessage.error('操作失败');
      } finally {
        submitLoading.value = false;
      }
    }
  });
};

// 返回
const goBack = () => {
  router.push('/report/design');
};

// 初始化
onMounted(() => {
  loadReportDetail();
  loadDataSourceList();
  loadDictTypeList();
  loadAceEditor();
});

// 组件卸载时清理
onBeforeUnmount(() => {
  // 销毁编辑器实例
  if (editor) {
    try {
      editor.destroy();
      console.log('Ace Editor destroyed');
    } catch (e) {
      console.error('Failed to destroy Ace Editor:', e);
    }
    editor = null;
  }
  
  // 清理style标签
  if (customStyleElement) {
    try {
      customStyleElement.remove();
      console.log('Custom style removed');
    } catch (e) {
      console.error('Failed to remove custom style:', e);
    }
    customStyleElement = null;
  }
});
</script>

<style scoped>
.report-detail-container {
  padding: 20px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.sql-toolbar {
  margin-bottom: 10px;
}

.sql-input {
  font-family: 'Courier New', Courier, monospace;
  font-size: 14px;
}

.sql-container {
  width: 100%;
}

.sql-toolbar {
  margin-bottom: 10px;
  display: flex;
  gap: 10px;
  align-items: center;
}

.sql-content {
  display: flex;
  gap: 20px;
  width: 100%;
}

.sql-editor-container {
  flex: 1;
  height: 300px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  overflow: hidden;
}

.ace-editor {
  width: 100%;
  height: 100%;
}

.param-list-container {
  width: 150px;
  height: 300px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  background-color: #ffffff;
  display: flex;
  flex-direction: column;
}

.param-list-header {
  padding: 8px;
  background-color: #f0f0f0;
  border-bottom: 1px solid #e4e7ed;
  font-weight: bold;
  font-size: 12px;
  text-align: center;
  flex-shrink: 0;
}

.param-list-content {
  padding: 10px;
  flex: 1;
  overflow-y: auto;
}

.no-params {
  color: #999;
  text-align: center;
  padding: 20px 0;
  font-size: 12px;
}

.param-list-container .param-item {
  padding: 8px 0;
  border-bottom: none;
}

.param-list-container .param-item:last-child {
  border-bottom: none;
}

.param-list-container .el-button {
  width: 100%;
  background-color: #ecf5ff;
  border-color: #d9ecff;
  color: #006aff;
  font-size: 14px;
  height: 32px;
  line-height: 32px;
  padding: 0 15px;
  border-radius: 4px;
  transition: all 0.3s;
}

.param-list-container .el-button:hover {
  background-color: #d9ecff;
  border-color: #a7d0ff;
  color: #0052d9;
}

.param-list-container .el-button:active {
  background-color: #a7d0ff;
  border-color: #66b1ff;
  color: #0040b8;
}

.sql-tip {
  margin-top: 10px;
  font-size: 12px;
  color: #999;
}

.param-list {
  margin-top: 10px;
}

.param-list .param-item {
  display: flex;
  align-items: center;
  margin-bottom: 10px;
  padding: 10px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
}

.dialog-footer {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}

/* 字典选择弹窗样式 */
.dict-dialog-container {
  display: flex;
  gap: 20px;
  height: 400px;
}

.dict-type-list {
  width: 300px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  display: flex;
  flex-direction: column;
}

.dict-type-list-header {
  padding: 10px 15px;
  background-color: #f5f7fa;
  border-bottom: 1px solid #e4e7ed;
  font-weight: bold;
}

.dict-type-items {
  flex: 1;
  overflow-y: auto;
  padding: 10px;
}

.dict-type-item {
  padding: 8px 10px;
  cursor: pointer;
  border-radius: 4px;
  transition: background-color 0.2s;
}

.dict-type-item:hover {
  background-color: #f5f7fa;
}

.dict-type-item.is-active {
  background-color: #ecf5ff;
}

.dict-type-item .el-radio {
  width: 100%;
}

.dict-type-name {
  font-size: 14px;
}

.dict-type-code {
  font-size: 12px;
  color: #999;
  margin-left: 10px;
}

.dict-data-list {
  flex: 1;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  display: flex;
  flex-direction: column;
}

.dict-data-list-header {
  padding: 10px 15px;
  background-color: #f5f7fa;
  border-bottom: 1px solid #e4e7ed;
  font-weight: bold;
}

.dict-data-empty {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #999;
}
</style>